using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

// H3: altiplano al atardecer, bocamina "Sta. Bárbara - Nivel 3", galería con el altar del Tío y puerta sellada.
// Ejes: el jugador empieza al sur (z = -45) y camina al norte por un sendero que sube 2 m hasta la bocamina (z = 26).
public static partial class ConstruirOruro
{
    const float Piso = 2f;          // cota del piso de la mina y de la explanada
    const float Boca = 26f;         // z de la bocamina
    const float Fondo = 78f;        // z de la puerta sellada
    const float Nicho = 44f;        // z del altar del Tío (nicho a la derecha, +x)

    static Material roca, rocaCerro, madera, metal, barro, tierraMat;
    static readonly string[] Rocas = { "moon_rock_01", "moon_rock_02", "moon_rock_03", "moon_rock_04", "moon_rock_05", "moon_rock_06", "moon_rock_07" };

    // Devuelve la posición de inicio del jugador
    static Vector3 CrearEscenario()
    {
        mallasCaja.Clear();
        // Texturas CC0 de Poly Haven (Assets/Terceros/PolyHaven); las cajas llevan UV en metros, así "metros" = tamaño real de una repetición
        roca = MatFoto("Roca", "rock_wall_02", 2.5f, new Color(0.4f, 0.32f, 0.26f)); // tinte cálido oscuro: sin él la galería parece un pasillo gris claro
        rocaCerro = MatFoto("RocaCerro", "cliff_side", 6f, Color.white);
        madera = MatFoto("Madera", "old_planks_02", 1.5f, new Color(0.8f, 0.7f, 0.6f));
        tierraMat = MatFoto("TierraMina", "dry_ground_rocks", 2f, new Color(0.8f, 0.72f, 0.65f));
        metal = MatFoto("Metal", "rusty_metal_02", 1f, new Color(0.45f, 0.38f, 0.34f), 0.4f);
        barro = Mat("Barro", new Color(0.45f, 0.17f, 0.11f));

        Ambiente();
        var terreno = CrearTerreno();
        Exterior(terreno);
        Galeria();
        Interacciones();
        AltarTio();
        Amigo(terreno);
        Mineros(terreno);
        Limites();
        SondasDeLuz();

        float zInicio = -45f;
        return new Vector3(Sendero(zInicio), terreno.SampleHeight(new Vector3(Sendero(zInicio), 0, zInicio)) + 0.05f, zInicio);
    }

    // ---------- Altura del terreno (metros) ----------
    static float Sendero(float z) => 5f * Mathf.Sin(z * 0.07f) * (1f - Suave(0f, 15f, z));
    static float Suave(float a, float b, float v) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));

    static float Altura(float x, float z)
    {
        float suelo = Piso * Suave(-25f, 15f, z);
        float colinas = Mathf.PerlinNoise(x * 0.035f + 20f, z * 0.035f + 20f) * 7f * Suave(6f, 30f, Mathf.Abs(x - Sendero(z)));
        // Cerro de la mina: sube desde z = 20, dejando una zanja plana |x| < 4.5 (cerrada tras el fondo) donde va la galería
        float abierto = z > 20f ? Mathf.Max(Suave(4.5f, 8f, Mathf.Abs(x)), Suave(Fondo + 4f, Fondo + 12f, z)) : 1f;
        float cerro = 16f * Suave(20f, 32f, z);
        float borde = 25f * Suave(60f, 95f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
        // Bajo la galería el terreno queda 0.3 m por debajo de su piso (evita z-fighting)
        float hundido = 0.3f * (1f - abierto) * Suave(Boca - 1f, Boca + 1f, z);
        return suelo + colinas + (cerro + borde) * abierto - hundido;
    }

    static void Ambiente()
    {
        var sol = new GameObject("Sol").AddComponent<Light>();
        sol.type = LightType.Directional;
        sol.lightmapBakeType = LightmapBakeType.Mixed;
        sol.color = new Color(1f, 0.58f, 0.32f);
        sol.intensity = 1.1f;
        sol.shadows = LightShadows.Soft;
        sol.transform.rotation = Quaternion.Euler(35, -50, 0); // atardecer desde el sureste: ilumina la cara del cerro y las colinas del sur no tapan el inicio

        // HDRI CC0 "rogland_sunset" (atardecer árido); _Rotation alinea su sol con la luz direccional
        var cielo = new Material(Shader.Find("Skybox/Cubemap"));
        cielo.SetTexture("_Tex", AssetDatabase.LoadAssetAtPath<Cubemap>(PH + "rogland_sunset/rogland_sunset_2k.hdr"));
        cielo.SetFloat("_Exposure", 0.9f);
        cielo.SetFloat("_Rotation", 0f);
        AssetDatabase.DeleteAsset(CarpetaMat + "/Cielo.mat");
        AssetDatabase.CreateAsset(cielo, CarpetaMat + "/Cielo.mat");
        RenderSettings.skybox = cielo;
        RenderSettings.sun = sol;
        RenderSettings.subtractiveShadowColor = new Color(0.32f, 0.26f, 0.3f);
        RenderSettings.ambientMode = AmbientMode.Trilight; // explícito: no depende de recalcular la sonda del cielo
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.36f, 0.42f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.27f, 0.24f);
        RenderSettings.ambientGroundColor = new Color(0.12f, 0.09f, 0.08f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.5f, 0.38f, 0.38f);
        RenderSettings.fogStartDistance = 15;
        RenderSettings.fogEndDistance = 90;

        // Luz horneada barata: CPU, 3 texels/m, 1 rebote; el sol es Mixed (Subtractive) para que lo dinámico tenga sombra
        var luz = new LightingSettings
        {
            lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
            bakedGI = true, realtimeGI = false,
            mixedBakeMode = MixedLightingMode.Subtractive,
            lightmapResolution = 3, lightmapMaxSize = 1024,
            directSampleCount = 16, indirectSampleCount = 64, maxBounces = 1,
        };
        AssetDatabase.DeleteAsset("Assets/Scenes/Oruro.lighting");
        AssetDatabase.CreateAsset(luz, "Assets/Scenes/Oruro.lighting");
        Lightmapping.lightingSettings = luz;
    }

    static Terrain CrearTerreno()
    {
        const int res = 257; const float lado = 200f, alto = 45f;
        var datos = new TerrainData { heightmapResolution = res, alphamapResolution = 256, size = new Vector3(lado, alto, lado) };
        var h = new float[res, res];
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
                h[j, i] = Altura(i / (res - 1f) * lado - lado / 2, j / (res - 1f) * lado - lado / 2) / alto;
        datos.SetHeights(0, 0, h);

        var capas = new[] { Capa("Tierra", "dry_ground_rocks", 4), Capa("Camino", "rocky_trail_02", 3), Capa("RocaTerreno", "cliff_side", 8), Capa("Pedregal", "rocks_ground_05", 5) };
        datos.terrainLayers = capas;
        int ar = datos.alphamapResolution;
        var mapa = new float[ar, ar, 4];
        for (int j = 0; j < ar; j++)
            for (int i = 0; i < ar; i++)
            {
                float x = i / (ar - 1f) * lado - lado / 2, z = j / (ar - 1f) * lado - lado / 2;
                float pend = datos.GetSteepness(i / (ar - 1f), j / (ar - 1f));
                // Ruido fino en los bordes (sendero y roca) y manchas grandes de pedregal: sin él el suelo es un solo color
                float fino = Mathf.PerlinNoise(x * 0.35f + 50f, z * 0.35f + 50f) - 0.5f;
                float camino = z < Boca ? 1f - Suave(1.0f, 2.6f, Mathf.Abs(x - Sendero(z)) + fino * 1.2f) : 0f;
                float rocoso = Suave(22f, 40f, pend + fino * 14f) * (1 - camino);
                float pedregal = Suave(0.45f, 0.7f, Mathf.PerlinNoise(x * 0.04f + 40f, z * 0.04f + 17f) + fino * 0.25f) * (1 - camino - rocoso);
                mapa[j, i, 1] = camino;
                mapa[j, i, 2] = rocoso;
                mapa[j, i, 3] = pedregal;
                mapa[j, i, 0] = 1 - camino - rocoso - pedregal;
            }
        datos.SetAlphamaps(0, 0, mapa);
        AssetDatabase.DeleteAsset(CarpetaMat + "/Terreno.asset");
        AssetDatabase.CreateAsset(datos, CarpetaMat + "/Terreno.asset");

        var go = Terrain.CreateTerrainGameObject(datos);
        go.name = "Altiplano";
        go.transform.position = new Vector3(-lado / 2, 0, -lado / 2);
        go.isStatic = true;
        go.AddComponent<TeleportationArea>();
        var t = go.GetComponent<Terrain>();
        t.basemapDistance = 300; // shortcut: evita el basemap borroso; si pesa en Quest, bajarlo
        return t;
    }

    const string PH = "Assets/Terceros/PolyHaven/";
    static Texture2D TexPH(string asset, string mapa) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{PH}{asset}/{asset}_{mapa}_1k.jpg");

    static TerrainLayer Capa(string nombre, string asset, float metros)
    {
        var ruta = $"{CarpetaMat}/{nombre}.terrainlayer";
        AssetDatabase.DeleteAsset(ruta);
        var c = new TerrainLayer { diffuseTexture = TexPH(asset, "diff"), normalMapTexture = TexPH(asset, "nor_gl"), tileSize = Vector2.one * metros, smoothness = 0.05f };
        AssetDatabase.CreateAsset(c, ruta);
        return c;
    }

    // Material URP Lit con difuso + normal de Poly Haven
    static Material MatFoto(string nombre, string asset, float metros, Color tinte, float suavidad = 0.15f)
    {
        var ruta = $"{CarpetaMat}/{nombre}.mat";
        AssetDatabase.DeleteAsset(ruta);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", TexPH(asset, "diff"));
        m.SetColor("_BaseColor", tinte);
        m.SetTexture("_BumpMap", TexPH(asset, "nor_gl"));
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", suavidad);
        // Sin reflejo del cielo: dentro de la mina el skybox HDRI agrisaba las paredes
        m.SetFloat("_EnvironmentReflections", 0);
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.SetTextureScale("_BaseMap", Vector2.one / metros);
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    // Cubo con UV en metros por cara: la textura mantiene el mismo tamaño en cajas de cualquier medida (va embebido en la escena)
    static readonly Dictionary<Vector3, Mesh> mallasCaja = new Dictionary<Vector3, Mesh>();
    static Mesh MallaCaja(Mesh cubo, Vector3 e)
    {
        if (mallasCaja.TryGetValue(e, out var m)) return m;
        m = Object.Instantiate(cubo);
        m.name = "Caja" + e;
        var v = m.vertices; var n = m.normals; var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var p = Vector3.Scale(v[i], e);
            var a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            uv[i] = a.x > 0.5f ? new Vector2(p.z, p.y) : a.y > 0.5f ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
        }
        m.uv = uv;
        m.RecalculateTangents();
        return mallasCaja[e] = m;
    }

    // Modelo de Poly Haven instanciado (estático; MeshCollider opcional)
    static GameObject Modelo(string asset, Transform padre, Vector3 pos, float escala, float rotY, bool colision)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PH}{asset}/{asset}.fbx"), padre);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0) * go.transform.rotation);
        go.transform.localScale *= escala;
        foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        if (colision) foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>();
        return go;
    }

    static GameObject Prim(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat, bool colision = true)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.SetParent(padre);
        go.transform.position = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (tipo == PrimitiveType.Cube) { var mf = go.GetComponent<MeshFilter>(); mf.sharedMesh = MallaCaja(mf.sharedMesh, escala); }
        if (!colision) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.isStatic = true;
        return go;
    }

    static Vector3 EnSuelo(Terrain t, float x, float z, float dy = 0) => new Vector3(x, t.SampleHeight(new Vector3(x, 0, z)) + dy, z);

    // ---------- Exterior ----------
    static void Exterior(Terrain t)
    {
        var exterior = new GameObject("Exterior").transform;
        var colores = new[] { new Color(0.9f, 0.15f, 0.2f), new Color(1f, 0.85f, 0.1f), new Color(0.1f, 0.6f, 0.25f), new Color(0.2f, 0.45f, 0.95f), new Color(0.95f, 0.45f, 0.75f) };
        var serp = new Material[colores.Length];
        for (int i = 0; i < colores.Length; i++) serp[i] = Mat("Serpentina" + i, colores[i]);
        var vidrio = Mat("Botella", new Color(0.15f, 0.35f, 0.15f));

        // Apachetas (montículos de piedras con ofrendas) junto al sendero
        foreach (float z in new[] { -38f, -18f, 2f })
            Apacheta(exterior, EnSuelo(t, Sendero(z) + 2.6f, z), vidrio);
        Apacheta(exterior, EnSuelo(t, -3.6f, 21f), vidrio);

        // Cruces en la ladera
        foreach (var (x, z) in new[] { (14f, -22f), (16.5f, -17f), (-18f, -6f) })
        {
            var p = EnSuelo(t, x, z);
            Caja("Cruz", exterior, p + Vector3.up * 1f, new Vector3(0.14f, 2f, 0.14f), madera);
            Caja("CruzBrazo", exterior, p + Vector3.up * 1.45f, new Vector3(0.9f, 0.12f, 0.12f), madera);
        }

        // Rocas sueltas en las colinas (moon_rock mide ~0.1-0.25 m: se escala a bloques de 1-4 m) y matas de paja brava
        var rnd = new System.Random(3);
        for (int n = 0; n < 32; n++)
        {
            float x = (float)rnd.NextDouble() * 120 - 60, z = (float)rnd.NextDouble() * 80 - 60;
            if (Mathf.Abs(x - Sendero(z)) < 5) continue;
            Modelo(Rocas[n % Rocas.Length], exterior, EnSuelo(t, x, z, -0.1f), 8f + (float)rnd.NextDouble() * 14f, (float)rnd.NextDouble() * 360, true);
        }
        for (int n = 0; n < 20; n++)
        {
            float x = (float)rnd.NextDouble() * 90 - 45, z = (float)rnd.NextDouble() * 70 - 55;
            if (Mathf.Abs(x - Sendero(z)) < 2.5f) continue;
            Modelo(n % 4 == 0 ? "dry_branches_medium_01" : "shrub_03", exterior, EnSuelo(t, x, z), 0.8f + (float)rnd.NextDouble() * 0.6f, (float)rnd.NextDouble() * 360, false);
        }
        // Detalle fino cerca del recorrido: piedras pequeñas y matas, sin colisión y con sondas de luz (no gastan lightmap)
        var rndFino = new System.Random(11);
        for (int n = 0; n < 220; n++)
        {
            float z = (float)rndFino.NextDouble() * 78 - 56, x = Sendero(z) + ((float)rndFino.NextDouble() * 44 - 22);
            if (Mathf.Abs(x - Sendero(z)) < 1.2f) continue; // el sendero queda despejado
            float giro = (float)rndFino.NextDouble() * 360;
            var go = n % 3 == 0
                ? Modelo(new[] { "shrub_03", "shrub_04", "dry_branches_medium_01" }[n / 3 % 3], exterior, EnSuelo(t, x, z), 0.5f + (float)rndFino.NextDouble() * 0.7f, giro, false)
                : Modelo(Rocas[n % Rocas.Length], exterior, EnSuelo(t, x, z, -0.03f), 1.2f + (float)rndFino.NextDouble() * 3f, giro, false);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>()) r.receiveGI = UnityEngine.ReceiveGI.LightProbes;
        }

        // Atrezo minero junto a la bocamina
        Modelo("wooden_crate_02", exterior, new Vector3(-2.6f, Piso, Boca - 2.2f), 1f, 20, true);
        Modelo("wooden_crate_01", exterior, new Vector3(-2.7f, Piso + 0.46f, Boca - 2.1f), 1f, 5, true);
        Modelo("Barrel_01", exterior, new Vector3(2.6f, Piso, Boca - 1.6f), 1f, 0, true);
        Modelo("picke_dirty_01", exterior, new Vector3(-2.1f, Piso, Boca - 0.85f), 1f, 0, false).transform.rotation *= Quaternion.Euler(-12, 0, 0);

        // Fachada de la bocamina: muros a ambos lados (cierran la zanja del cerro) y bloque de roca encima de la galería
        foreach (float lado in new[] { -1f, 1f })
            Caja("Fachada", exterior, new Vector3(lado * 4.85f, Piso + 1.6f, Boca), new Vector3(5.4f, 3.4f, 1f), rocaCerro);
        Caja("Cerro", exterior, new Vector3(0, Piso + 3.2f + 5f, (Boca + Fondo + 8f) / 2), new Vector3(15f, 10f, Fondo + 8f - Boca), rocaCerro);
        // Peñascos encima del bloque para que la silueta no sea un rectángulo
        for (int i = 0; i < 6; i++)
            Modelo(Rocas[i % Rocas.Length], exterior, new Vector3((i % 2 == 0 ? -2f : 2.5f), Piso + 11f, Boca + 5f + i * 9f), 60f, i * 70f, false);
        // Rocas apoyadas sobre los muros de la fachada, hundidas en el cerro; ninguna en el centro para no tapar el letrero
        foreach (float x in new[] { -6.5f, -4.2f, 4.2f, 6.5f })
            Modelo(Rocas[(int)(x + 10) % Rocas.Length], exterior, new Vector3(x, Piso + 3.1f, Boca + 0.4f), 16f, x * 40f, false);

        // Marco de madera, letrero y serpentinas de la ch'alla
        var boca = new GameObject("Bocamina").transform;
        boca.SetParent(exterior);
        foreach (float lado in new[] { -1f, 1f })
            Caja("Poste", boca, new Vector3(lado * 1.75f, Piso + 1.65f, Boca - 0.65f), new Vector3(0.35f, 3.3f, 0.35f), madera);
        Caja("Dintel", boca, new Vector3(0, Piso + 3.4f, Boca - 0.65f), new Vector3(4.2f, 0.4f, 0.4f), madera);
        Caja("Letrero", boca, new Vector3(0, Piso + 4.05f, Boca - 0.75f), new Vector3(3.2f, 0.7f, 0.08f), madera);
        Cartel("Sta. Bárbara - Nivel 3", new Vector3(0, Piso + 4.05f, Boca - 0.8f), 0, 0.7f).transform.SetParent(boca);
        for (int i = 0; i < 14; i++)
        {
            float x = -1.6f + i * 0.25f, largo = 0.4f + (i * 37 % 5) * 0.12f;
            Caja("Serpentina", boca, new Vector3(x, Piso + 3.2f - largo / 2, Boca - 0.9f), new Vector3(0.04f, largo, 0.01f), serp[i % serp.Length])
                .GetComponent<Collider>().enabled = false;
        }
    }

    static void Apacheta(Transform padre, Vector3 p, Material vidrio)
    {
        var a = new GameObject("Apacheta").transform;
        a.SetParent(padre);
        a.position = p;
        float[] radios = { 0.55f, 0.45f, 0.35f, 0.25f };
        for (int nivel = 0; nivel < radios.Length; nivel++)
            for (int k = 0; k < 5 - nivel; k++)
            {
                float ang = k * Mathf.PI * 2 / (5 - nivel) + nivel;
                var off = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * radios[nivel] * 0.7f;
                Modelo("moon_rock_02", a, p + off + Vector3.up * (nivel * 0.22f), radios[nivel] * (nivel == 0 ? 3.5f : 2.5f), ang * 90f, nivel == 0);
            }
        Prim(PrimitiveType.Cylinder, "Botella", a, p + new Vector3(0.8f, 0.15f, 0.2f), new Vector3(0.08f, 0.15f, 0.08f), vidrio, false);
        Prim(PrimitiveType.Cylinder, "Botella", a, p + new Vector3(0.7f, 0.06f, -0.3f), new Vector3(0.08f, 0.15f, 0.08f), vidrio, false)
            .transform.rotation = Quaternion.Euler(90, 30, 0);
    }

    // ---------- Galería (z = 26 → 80), piso a 2 m, 3.5 m de ancho y 3 m de alto, en tramos de 4 m para que la textura no se estire ----------
    static void Galeria()
    {
        var g = new GameObject("Galeria").transform;
        var bombilla = Mat("Bombilla", new Color(1f, 0.8f, 0.5f), null, 1, new Color(2f, 1.4f, 0.6f));
        for (float z = Boca; z < Fondo + 2f; z += 4f)
        {
            float c = z + 2f;
            var suelo = Caja("Piso", g, new Vector3(0, Piso - 0.1f, c), new Vector3(3.5f, 0.2f, 4f), tierraMat);
            suelo.AddComponent<TeleportationArea>();
            Caja("Techo", g, new Vector3(0, Piso + 3.1f, c), new Vector3(10f, 0.2f, 4f), roca);
            Caja("ParedIzq", g, new Vector3(-1.95f, Piso + 1.5f, c), new Vector3(0.4f, 3f, 4f), roca);
            if (z != Nicho - 2f) Caja("ParedDer", g, new Vector3(1.95f, Piso + 1.5f, c), new Vector3(0.4f, 3f, 4f), roca);
            // Cuadro de entibado
            foreach (float lado in new[] { -1f, 1f })
                Caja("Puntal", g, new Vector3(lado * 1.55f, Piso + 1.45f, z + 0.2f), new Vector3(0.2f, 2.9f, 0.2f), madera);
            Caja("Sombrero", g, new Vector3(0, Piso + 2.85f, z + 0.2f), new Vector3(3.3f, 0.2f, 0.25f), madera);
        }
        Caja("ParedFondo", g, new Vector3(0, Piso + 1.5f, Fondo + 2.2f), new Vector3(3.5f, 3f, 0.4f), roca);

        // Nicho del Tío (lado derecho)
        Caja("NichoFondo", g, new Vector3(3.95f, Piso + 1.5f, Nicho), new Vector3(0.4f, 3f, 4.4f), roca);
        foreach (float dz in new[] { -2f, 2f })
            Caja("NichoLado", g, new Vector3(2.95f, Piso + 1.5f, Nicho + dz), new Vector3(1.8f, 3f, 0.4f), roca);
        Caja("NichoPiso", g, new Vector3(2.95f, Piso - 0.1f, Nicho), new Vector3(1.8f, 0.2f, 3.6f), tierraMat);

        // Rieles (sin colisión: la carretilla de H4 los sigue por código) y durmientes
        foreach (float x in new[] { -0.45f, 0.45f })
            Caja("Riel", g, new Vector3(x, Piso + 0.07f, (Boca - 6f + Fondo - 2f) / 2), new Vector3(0.07f, 0.1f, Fondo - Boca + 4f), metal)
                .GetComponent<Collider>().enabled = false;
        for (float z = Boca - 6f; z < Fondo - 2f; z += 1.2f)
            Caja("Durmiente", g, new Vector3(0, Piso + 0.02f, z), new Vector3(1.3f, 0.06f, 0.2f), madera).GetComponent<Collider>().enabled = false;

        // Focos horneados cada ~12 m
        foreach (float z in new[] { 30f, 41f, 54f, 66f, 75f })
        {
            // Farol colgado del techo, con la bombilla emisiva dentro del vidrio
            Modelo("wooden_lantern_01", g, new Vector3(0, Piso + 2.45f, z), 1f, 0, false);
            Prim(PrimitiveType.Sphere, "Foco", g, new Vector3(0, Piso + 2.65f, z), Vector3.one * 0.07f, bombilla, false);
            Luz("LuzFoco", new Vector3(0, Piso + 2.4f, z), new Color(1f, 0.72f, 0.4f), 7f, 1.2f, g); // tenue: zonas oscuras entre focos
        }
        Modelo("picke_dirty_01", g, new Vector3(-1.6f, Piso, 37f), 1f, 90, false).transform.rotation *= Quaternion.Euler(0, 0, -14);
        Modelo("wooden_crate_02", g, new Vector3(-1.35f, Piso, 58f), 1f, 85, true);
        Modelo("Barrel_01", g, new Vector3(1.35f, Piso, 70f), 1f, 0, true);
        // Herramientas de minero repartidas por la galería
        Modelo("sledgehammer_01", g, new Vector3(-1.5f, Piso, 34f), 1f, 40, false);
        Modelo("wooden_bucket_01", g, new Vector3(1.4f, Piso, 50f), 1f, 0, true);
        Modelo("rusted_spade_01", g, new Vector3(-1.5f, Piso, 62f), 1f, 100, false);
        Modelo("wooden_ladder_02", g, new Vector3(1.3f, Piso, 72.3f), 1f, 90, false);
        Modelo("vintage_oil_lamp", g, new Vector3(2.5f, Piso, Nicho - 1.3f), 1f, 0, false);

        // Vetas de mineral en las paredes (estaño/plata): franjas delgadas inclinadas, sin colisión
        var veta = Mat("Veta", new Color(0.55f, 0.6f, 0.68f), null, 1, new Color(0.05f, 0.06f, 0.08f));
        var rndG = new System.Random(21);
        for (int n = 0; n < 34; n++)
        {
            float lado = n % 2 == 0 ? -1f : 1f, z = Boca + 1.5f + (float)rndG.NextDouble() * (Fondo - Boca - 3f);
            float alto = 0.4f + (float)rndG.NextDouble() * 2.1f, largo = 0.5f + (float)rndG.NextDouble() * 1.1f, giro = (float)rndG.NextDouble() * 70f - 35f;
            if (lado > 0 && Mathf.Abs(z - Nicho) < 2.6f) continue; // ahí está la abertura del nicho
            var v = Caja("Veta", g, new Vector3(lado * 1.745f, Piso + alto, z), new Vector3(0.03f, 0.05f + (float)rndG.NextDouble() * 0.09f, largo), veta);
            v.transform.rotation = Quaternion.Euler(giro, 0, 0);
            v.GetComponent<Collider>().enabled = false;
        }
        // Derrubios al pie de las paredes
        for (int n = 0; n < 16; n++)
        {
            float lado = n % 2 == 0 ? -1f : 1f, z = Boca + 2f + (float)rndG.NextDouble() * (Fondo - Boca - 4f);
            if (lado > 0 && Mathf.Abs(z - Nicho) < 2.6f) continue;
            Modelo(Rocas[n % Rocas.Length], g, new Vector3(lado * (1.45f + (float)rndG.NextDouble() * 0.15f), Piso - 0.03f, z), 2.5f + (float)rndG.NextDouble() * 3f, (float)rndG.NextDouble() * 360, false);
        }
        // Más enseres de trabajo
        Modelo("wooden_crate_01", g, new Vector3(-1.4f, Piso, 46.5f), 1f, 12, true);
        Modelo("wooden_crate_02", g, new Vector3(-1.4f, Piso + 0.46f, 46.4f), 0.9f, 40, true);
        Modelo("Barrel_01", g, new Vector3(-1.4f, Piso, 67.5f), 1f, 30, true);
        Modelo("wooden_bucket_01", g, new Vector3(-1.45f, Piso, 31.2f), 1f, 50, false);
        Modelo("wooden_ladder_02", g, new Vector3(-1.5f, Piso, 55f), 1f, 90, false);
        Modelo("picke_dirty_01", g, new Vector3(1.6f, Piso, 60.5f), 1f, -90, false).transform.rotation *= Quaternion.Euler(0, 0, -14);
        Modelo("sledgehammer_01", g, new Vector3(1.45f, Piso, 33.5f), 1f, 200, false);
        Modelo("rusted_spade_01", g, new Vector3(1.5f, Piso, 73f), 1f, 250, false);
        // Lámparas de aceite en el suelo con luz temblorosa (tiempo real, sin sombras)
        foreach (var p in new[] { new Vector3(1.45f, Piso, 36.5f), new Vector3(-1.45f, Piso, 50.5f), new Vector3(1.45f, Piso, 58.5f), new Vector3(-1.45f, Piso, 70f) })
        {
            Modelo("vintage_oil_lamp", g, p, 1f, p.z * 40f, false);
            var l = Luz("LuzLampara", p + new Vector3(-Mathf.Sign(p.x) * 0.15f, 0.35f, 0), new Color(1f, 0.6f, 0.25f), 4.5f, 1.6f, g);
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.shadows = LightShadows.None;
            l.gameObject.AddComponent<Parpadeo>();
        }

        // Puerta sellada al fondo con luz roja
        var puerta = new GameObject("PuertaSellada").transform;
        puerta.SetParent(g);
        for (int i = 0; i < 6; i++)
            Caja("Tablon", puerta, new Vector3(0, Piso + 0.3f + i * 0.48f, Fondo), new Vector3(3.4f, 0.4f, 0.1f), madera);
        foreach (float ang in new[] { 35f, -35f })
            Caja("Cruceta", puerta, new Vector3(0, Piso + 1.5f, Fondo - 0.08f), new Vector3(0.25f, 3.6f, 0.08f), madera).transform.rotation = Quaternion.Euler(0, 0, ang);
        Luz("LuzRoja", new Vector3(0, Piso + 2.6f, Fondo - 1f), new Color(1f, 0.08f, 0.05f), 6f, 2.5f, puerta);
        Prim(PrimitiveType.Sphere, "FocoRojo", puerta, new Vector3(0, Piso + 2.75f, Fondo - 0.2f), Vector3.one * 0.15f,
            Mat("FocoRojo", Color.red, null, 1, new Color(3f, 0.2f, 0.1f)), false);
    }

    static Light Luz(string nombre, Vector3 pos, Color c, float alcance, float intensidad, Transform padre)
    {
        var l = new GameObject(nombre).AddComponent<Light>();
        l.transform.SetParent(padre);
        l.transform.position = pos;
        l.type = LightType.Point; l.color = c; l.range = alcance; l.intensity = intensidad;
        l.lightmapBakeType = LightmapBakeType.Baked;
        l.shadows = LightShadows.Soft;
        return l;
    }

    // ---------- Altar del Tío: figura sobria sentada, mirando a la galería (-x), con ofrendas ----------
    static void AltarTio()
    {
        var altar = new GameObject("AltarTio").transform;
        float x = 3.25f, y = Piso;
        var coca = Mat("Coca", new Color(0.2f, 0.4f, 0.15f));
        var blanco = Mat("Cigarro", new Color(0.92f, 0.9f, 0.85f));

        Caja("Banco", altar, new Vector3(x + 0.15f, y + 0.3f, Nicho), new Vector3(0.9f, 0.6f, 1.4f), roca);
        // Estatua del Tío (la genera Herramientas/crear_tio.py): sentado en el banco, de cara a la galería (-x)
        var estatua = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Q + "Tio.fbx"), altar);
        var partes = estatua.GetComponentsInChildren<MeshRenderer>();
        foreach (var r in partes)
        {
            r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => matsPersonaje.TryGetValue(m.name, out var h) && h != null ? h
                : matsPersonaje[m.name] = Mat(m.name, m.color, null, 1, m.name == "Tio_Ojos" ? new Color(3f, 2f, 0.4f) : (Color?)null));
            r.receiveGI = UnityEngine.ReceiveGI.LightProbes; // el FBX no trae UV de lightmap
        }
        var cuerpo = System.Array.Find(partes, r => r.name == "Tio");
        var cabeza = System.Array.Find(partes, r => r.name == "Cabeza");
        var frente = Vector3.ProjectOnPlane(cuerpo.bounds.center - estatua.transform.position, Vector3.up); // las piernas salen hacia delante
        estatua.transform.position = new Vector3(x + 0.2f, y + 0.064f, Nicho); // asiento del modelo a 0.536 m, banco a 0.6
        estatua.transform.Rotate(0, Vector3.SignedAngle(frente, Vector3.left, Vector3.up), 0, Space.World);
        cuerpo.gameObject.isStatic = true; // la cabeza no: gira para seguir al jugador
        cuerpo.gameObject.AddComponent<MeshCollider>();
        Debug.Log($"[Oruro] Tío: cuerpo {cuerpo.bounds.min} - {cuerpo.bounds.max}, cuello {cabeza.transform.position}");
        var vivo = estatua.AddComponent<TioVivo>();
        vivo.cabeza = cabeza.transform;
        vivo.ojos = cabeza;
        vivo.luz = Luz("LuzOjos", cabeza.transform.position + new Vector3(-0.45f, 0.15f, 0), new Color(1f, 0.5f, 0.15f), 3.5f, 0f, altar);
        vivo.luz.lightmapBakeType = LightmapBakeType.Realtime;
        vivo.luz.shadows = LightShadows.None;
        var voz = new GameObject("VozTio").AddComponent<TextMeshPro>();
        voz.transform.SetParent(altar);
        voz.transform.SetPositionAndRotation(new Vector3(x - 0.3f, y + 2.55f, Nicho), Quaternion.Euler(0, 90, 0)); // se lee desde la galería
        voz.fontSize = 1.3f;
        voz.alignment = TextAlignmentOptions.Center;
        voz.color = new Color(1f, 0.75f, 0.35f);
        voz.outlineWidth = 0.2f;
        voz.rectTransform.sizeDelta = new Vector2(4f, 0.8f);
        voz.textWrappingMode = TextWrappingModes.NoWrap;
        voz.text = "";
        vivo.texto = voz;
        Caja("Peana", altar, new Vector3(x - 0.45f, y + 0.032f, Nicho), new Vector3(0.5f, 0.064f, 0.9f), roca);
        Prim(PrimitiveType.Cylinder, "Cigarro", altar, new Vector3(x - 0.04f, y + 1.59f, Nicho + 0.03f), new Vector3(0.025f, 0.06f, 0.025f), blanco, false)
            .transform.rotation = Quaternion.Euler(0, 0, 80);

        Luz("LuzNicho", new Vector3(x - 1.2f, y + 0.6f, Nicho), new Color(1f, 0.55f, 0.3f), 3.5f, 0.7f, altar); // penumbra: las velas de H4 lo iluminan del todo

        // Ofrendas a sus pies: coca, botellas, cigarros y velas (apagadas: H4 las enciende)
        var rnd = new System.Random(5);
        for (int i = 0; i < 12; i++)
            Caja("Coca", altar, new Vector3(x - 0.8f + (float)rnd.NextDouble() * 0.4f, y + 0.02f, Nicho - 0.4f + (float)rnd.NextDouble() * 0.8f), new Vector3(0.06f, 0.01f, 0.04f), coca)
                .GetComponent<Collider>().enabled = false;
        Modelo("wine_bottles_01", altar, new Vector3(x - 0.7f, y, Nicho + 0.65f), 0.9f, 90, false);
        var velas = new GameObject("Velas").transform;
        velas.SetParent(altar);
        var fuego = Mat("Llama", new Color(1f, 0.7f, 0.3f), null, 1, new Color(4f, 2f, 0.5f));
        var llamas = new List<GameObject>();
        var luces = new List<Light>();
        foreach (float dz in new[] { -0.3f, 0.3f })
        {
            var vela = new Vector3(x - 0.95f, y + 0.1f, Nicho + dz);
            Prim(PrimitiveType.Cylinder, "Vela", velas, vela, new Vector3(0.05f, 0.1f, 0.05f), blanco, false);
            var llama = Prim(PrimitiveType.Sphere, "Llama", velas, vela + Vector3.up * 0.14f, new Vector3(0.03f, 0.06f, 0.03f), fuego, false);
            llama.isStatic = false;
            llama.SetActive(false);
            llamas.Add(llama);
            var luz = Luz("LuzVela", vela + new Vector3(-0.1f, 0.3f, 0), new Color(1f, 0.6f, 0.25f), 3.5f, 1.4f, velas);
            luz.lightmapBakeType = LightmapBakeType.Realtime;
            luz.shadows = LightShadows.None;
            luz.enabled = false;
            luces.Add(luz);
        }

        // Serpentinas colgando sobre los hombros: cada una cuelga de un pivote en su extremo superior para poder mecerse
        var serpentinas = new GameObject("Serpentinas").transform;
        serpentinas.SetParent(altar);
        for (int i = 0; i < 10; i++)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{CarpetaMat}/Serpentina{i % 5}.mat");
            float largo = 0.5f + (i * 13 % 4) * 0.15f;
            var pivote = new GameObject("Pivote").transform;
            pivote.SetParent(serpentinas);
            pivote.position = new Vector3(x - 0.02f + (i % 3) * 0.04f, y + 1.52f, Nicho - 0.3f + i * 0.066f); // sobre el pecho y los hombros de la estatua
            var s = Caja("Serpentina", pivote, pivote.position + Vector3.down * largo / 2, new Vector3(0.012f, largo, 0.035f), m);
            s.GetComponent<Collider>().enabled = false;
            s.isStatic = false;
        }

        var tio = Trigger("Zona_AltarTio", new Vector3(0.8f, Piso + 1.5f, Nicho), new Vector3(4.6f, 3f, 3.2f)).AddComponent<AltarTio>();
        tio.llamas = llamas.ToArray();
        tio.luces = luces.ToArray();
        tio.serpentinas = serpentinas;
        tio.porton = Object.FindAnyObjectByType<PortonBocamina>();
    }

    static GameObject Trigger(string nombre, Vector3 pos, Vector3 tamano)
    {
        var go = new GameObject(nombre);
        go.transform.position = pos;
        var c = go.AddComponent<BoxCollider>();
        c.isTrigger = true;
        c.size = tamano;
        return go;
    }

    // ---------- Interacciones móviles de la galería (no estáticas) ----------
    static void Interacciones()
    {
        var hierro = MatFoto("Hierro", "rusty_metal_02", 0.8f, new Color(0.55f, 0.5f, 0.48f), 0.3f);

        // Portón de rejas: escondido sobre el techo, baja en z = Boca + 1.2 detrás del jugador
        var reja = new GameObject("RejaPorton");
        reja.transform.position = new Vector3(0, Piso + 3.1f, Boca + 1.2f);
        for (float bx = -1.5f; bx <= 1.51f; bx += 0.3f)
            Caja("Barrote", reja.transform, new Vector3(bx, Piso + 1.5f + 3.1f, Boca + 1.2f), new Vector3(0.06f, 3f, 0.06f), hierro);
        foreach (float by in new[] { 0.4f, 1.5f, 2.6f })
            Caja("Travesano", reja.transform, new Vector3(0, Piso + by + 3.1f, Boca + 1.2f), new Vector3(3.5f, 0.08f, 0.08f), hierro);
        foreach (var t in reja.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
        reja.AddComponent<Rigidbody>().isKinematic = true; // collider que se mueve: cinemático
        var luzRoja = Luz("LuzPorton", new Vector3(0, Piso + 2.6f, Boca + 2.5f), new Color(1f, 0.05f, 0.03f), 8f, 2f, reja.transform.parent);
        luzRoja.lightmapBakeType = LightmapBakeType.Realtime;
        luzRoja.shadows = LightShadows.None;
        luzRoja.enabled = false;
        var porton = Trigger("Zona_Porton", new Vector3(0, Piso + 1.5f, Boca + 7f), new Vector3(3.5f, 3f, 2f)).AddComponent<PortonBocamina>();
        porton.reja = reja.transform;
        porton.luzRoja = luzRoja;

        // Carretilla minera sobre los rieles
        var carro = new GameObject("Carretilla");
        carro.transform.position = new Vector3(0, Piso + 0.55f, Boca + 9f);
        var col = carro.AddComponent<BoxCollider>();
        col.size = new Vector3(0.95f, 0.7f, 1.3f);
        col.center = new Vector3(0, 0.1f, 0); // la base queda 0.3 m sobre el piso: no roza
        carro.AddComponent<Rigidbody>().mass = 80;
        var c = carro.AddComponent<Carretilla>();
        c.zMin = Boca + 2.5f; c.zMax = Fondo - 1.5f;
        var p = carro.transform.position;
        Prim(PrimitiveType.Cube, "Fondo", carro.transform, p + new Vector3(0, -0.15f, 0), new Vector3(0.9f, 0.06f, 1.25f), hierro, false);
        foreach (float lado in new[] { -1f, 1f })
        {
            Prim(PrimitiveType.Cube, "Lateral", carro.transform, p + new Vector3(lado * 0.45f, 0.12f, 0), new Vector3(0.05f, 0.55f, 1.25f), hierro, false);
            Prim(PrimitiveType.Cube, "Testero", carro.transform, p + new Vector3(0, 0.12f, lado * 0.62f), new Vector3(0.9f, 0.55f, 0.05f), hierro, false);
            foreach (float dz in new[] { -0.4f, 0.4f })
                Prim(PrimitiveType.Cylinder, "Rueda", carro.transform, p + new Vector3(lado * 0.45f, -0.32f, dz), new Vector3(0.24f, 0.03f, 0.24f), metal, false)
                    .transform.rotation = Quaternion.Euler(0, 0, 90);
        }
        Prim(PrimitiveType.Sphere, "Mineral", carro.transform, p + new Vector3(0, 0.25f, 0), new Vector3(0.8f, 0.35f, 1.1f), roca, false);
        foreach (var t in carro.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
    }

    // ---------- Amigo minero: 3 puntos fijos (sendero, bocamina, antes del altar) ----------
    const string Q = "Assets/Terceros/Quaternius/";
    static readonly Dictionary<string, Material> matsPersonaje = new Dictionary<string, Material>();

    // Personaje CC0 de Quaternius (Idle/Walk en bucle con Animation heredado: sin AnimatorController). Devuelve una raíz que mira a +z.
    static GameObject Personaje(string fbx, string nombre)
    {
        string ruta = Q + fbx + ".fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(ruta);
        if (imp.animationType != ModelImporterAnimationType.Legacy)
        {
            imp.animationType = ModelImporterAnimationType.Legacy;
            imp.animationWrapMode = WrapMode.Loop;
            imp.SaveAndReimport();
        }
        var raiz = new GameObject(nombre);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ruta), raiz.transform);
        // Colores planos del modelo pasados a Simple Lit, como el resto de la escena
        var rs = go.GetComponentsInChildren<Renderer>();
        foreach (var r in rs)
            r.sharedMaterials = System.Array.ConvertAll(r.sharedMaterials, m => matsPersonaje.TryGetValue(m.name, out var h) && h != null ? h : matsPersonaje[m.name] = Mat("Pers_" + m.name, m.color));
        // Los pies sobresalen hacia delante del cuerpo: si apuntan a -z el modelo viene girado
        float pies = System.Array.Find(rs, r => r.name.Contains("Feet")).bounds.center.z, cuerpo = System.Array.Find(rs, r => r.name.Contains("Body")).bounds.center.z;
        if (pies < cuerpo) go.transform.Rotate(0, 180, 0);
        var anim = go.GetComponent<Animation>();
        anim.clip = System.Array.Find(AnimationUtility.GetAnimationClips(go), c => c.name.EndsWith("Idle"));
        // Estatura por huesos (las bounds de mallas con skin no son fiables): tobillo-cabeza de un adulto ≈ 1.5 m
        var huesos = go.GetComponentsInChildren<Transform>();
        float tramo = System.Array.Find(huesos, h => h.name == "Head").position.y - System.Array.Find(huesos, h => h.name.StartsWith("Foot")).position.y;
        go.transform.localScale *= 1.5f / tramo;
        Debug.Log($"[Oruro] {nombre}: tobillo-cabeza {tramo:0.000} (escala ×{1.5f / tramo:0.000}), pies-cuerpo z {pies - cuerpo:0.000}, clips {anim.GetClipCount()}");
        return raiz;
    }

    static void Amigo(Terrain t)
    {
        var raiz = Personaje("Amigo", "Amigo");
        raiz.AddComponent<CapsuleCollider>().center = new Vector3(0, 0.9f, 0);

        var puntos = new List<Transform>();
        foreach (var p in new[] { EnSuelo(t, Sendero(-36f) - 1.6f, -36f), new Vector3(2.6f, Piso, Boca - 3f), new Vector3(-1.25f, Piso, Nicho - 4f) })
        {
            var punto = new GameObject("PuntoAmigo").transform;
            punto.position = p;
            puntos.Add(punto);
        }
        raiz.transform.position = puntos[0].position;
        raiz.AddComponent<AmigoGuia>().puntos = puntos.ToArray();
    }

    // Mineros: cada uno dice sus líneas cuando el jugador se acerca; el de la entrada además se va hacia dentro de la mina
    static void Mineros(Terrain t)
    {
        var destino = new GameObject("DestinoMinero").transform;
        destino.position = new Vector3(-1.2f, Piso, Boca + 9f);
        Minero("MineroAviso", "Minero", EnSuelo(t, -2.5f, Boca - 7f), 180, destino,
            "...", "<i>El minero se queda mirándote fijamente</i>", "No deberías considerar entrar acá...\nel Tío es muy travieso.");
        Minero("MineroSendero", "Minero2", EnSuelo(t, Sendero(-10f) + 2.5f, -10f), 200, null, "¿Subes a la Santa Bárbara?\nNo vayas con las manos vacías.");
        Minero("MineroExplanada", "Minero", EnSuelo(t, 5.5f, Boca - 12f), 230, null, "Hoy el cerro está inquieto, compañero.");
        Minero("MineroGaleria", "Minero2", new Vector3(1.3f, Piso, Nicho + 8f), 180, null, "Déjale su coquita al Tío\ny él te va a cuidar.");
        Minero("MineroFondo", "Minero", new Vector3(-1.3f, Piso, 64f), 180, null, "Más al fondo no pases...\nahí ya no es nuestro.");
    }

    static void Minero(string nombre, string fbx, Vector3 pos, float giro, Transform destino, params string[] lineas)
    {
        var m = Personaje(fbx, nombre);
        m.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));
        var texto = new GameObject("Dialogo").AddComponent<TextMeshPro>();
        texto.transform.SetParent(m.transform, false);
        texto.transform.localPosition = new Vector3(0, 2.2f, 0);
        texto.transform.localRotation = Quaternion.Euler(0, 180, 0); // el minero mira al jugador: el texto se lee desde delante
        texto.fontSize = 1.2f;
        texto.alignment = TextAlignmentOptions.Bottom;
        texto.color = new Color(0.95f, 0.88f, 0.7f);
        texto.outlineWidth = 0.2f;
        texto.rectTransform.sizeDelta = new Vector2(4f, 1f);
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.text = "";
        var aviso = m.AddComponent<MineroAviso>();
        aviso.texto = texto;
        aviso.destino = destino;
        aviso.lineas = lineas;
    }

    static void Limites()
    {
        var l = new GameObject("Limites").transform;
        // Sur, este, oeste y norte (en z = Boca - 1, con hueco de ±3.5 m frente a la bocamina para no subir al cerro)
        foreach (var (pos, tam) in new[] { (new Vector3(0, 20, -62), new Vector3(140, 40, 1)), (new Vector3(62, 20, 0), new Vector3(1, 40, 140)),
                                           (new Vector3(-62, 20, 0), new Vector3(1, 40, 140)),
                                           (new Vector3(-38.5f, 20, Boca - 1f), new Vector3(70, 40, 1)), (new Vector3(38.5f, 20, Boca - 1f), new Vector3(70, 40, 1)) })
        {
            var go = new GameObject("Limite");
            go.transform.SetParent(l);
            go.transform.position = pos;
            go.AddComponent<BoxCollider>().size = tam;
        }
    }

    static void SondasDeLuz()
    {
        var sondas = new List<Vector3>();
        for (float z = -50; z <= Boca; z += 8)
            foreach (float dx in new[] { -3f, 3f })
                foreach (float y in new[] { 1f, 3f })
                    sondas.Add(new Vector3(Sendero(z) + dx, Altura(Sendero(z), z) + y, z));
        for (float z = Boca + 1; z <= Fondo; z += 3)
            foreach (float x in new[] { -1.2f, 1.2f })
                foreach (float y in new[] { 0.5f, 2.5f })
                    sondas.Add(new Vector3(x, Piso + y, z));
        sondas.Add(new Vector3(2.8f, Piso + 1.2f, Nicho));
        var g = new GameObject("SondasDeLuz").AddComponent<LightProbeGroup>();
        g.probePositions = sondas.ToArray();
    }

    static GameObject Cartel(string texto, Vector3 pos, float rotY, float tamano)
    {
        var go = new GameObject("Cartel");
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = 4 * tamano;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.95f, 0.88f, 0.7f);
        tmp.rectTransform.sizeDelta = new Vector2(3.2f, 0.7f);
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        return go;
    }
}
