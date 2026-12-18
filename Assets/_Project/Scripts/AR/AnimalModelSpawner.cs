using UnityEngine;

/// <summary>
/// Memunculkan model 3D hewan di atas marker. Model hasil generate (Hunyuan3D dsb.)
/// punya skala dan titik pusat acak, jadi model dipusatkan dan sisi terpanjangnya
/// dibuat sama dengan animal.modelScale meter, melayang sedikit di atas halaman.
/// Hierarki: anchor (melayang/berputar) → fit (skala + offset) → model.
/// Sumbu Y marker = arah keluar dari halaman (sama di Vuforia dan AR Foundation).
/// Di layar scan (faceCamera = true) ada satu lapis lagi: marker → "Tegak" (selalu berdiri
/// menghadap kamera, FaceCamera) → anchor. Jadi walau buku berbaring di meja dan HP melihat
/// dari atas, hewan tetap terlihat dari samping seperti di penampil model Jelajah.
/// </summary>
public static class AnimalModelSpawner
{
    private static void Remove(Object o)
    {
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }

    public static GameObject SpawnFitted(AnimalInfo animal, Transform marker, bool faceCamera = false)
    {
        Transform parent = marker;
        if (faceCamera)
        {
            var upright = new GameObject("Tegak");
            upright.transform.SetParent(marker, false);
            upright.AddComponent<FaceCamera>();
            parent = upright.transform;
        }

        GameObject anchor = new GameObject(animal.displayName);
        anchor.transform.SetParent(parent, false);

        GameObject fit = new GameObject("Fit");
        fit.transform.SetParent(anchor.transform, false);

        GameObject model = animal.prefab != null
            ? Object.Instantiate(animal.prefab, fit.transform, false)
            : CreatePlaceholder(animal, fit.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.Euler(animal.modelRotation);
        model.transform.localScale = Vector3.one;
        foreach (Collider c in model.GetComponentsInChildren<Collider>()) Remove(c);

        // Batas model dalam ruang lokal "fit" (skala 1).
        Bounds b = new Bounds();
        bool has = false;
        Matrix4x4 toFit = fit.transform.worldToLocalMatrix;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
        {
            Bounds rb = r.bounds;
            Vector3 c = rb.center, e = rb.extents;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 p = toFit.MultiplyPoint3x4(corner);
                if (!has) { b = new Bounds(p, Vector3.zero); has = true; }
                else b.Encapsulate(p);
            }
        }

        float longest = has ? Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) : 1f;
        float scale = longest > 0.0001f ? animal.modelScale / longest : animal.modelScale;
        model.transform.localPosition = -b.center;
        fit.transform.localScale = Vector3.one * scale;

        if (faceCamera)
        {
            // titik tengah model melayang di atas tengah marker; arah "atas" model = atas layar
            parent.localPosition = new Vector3(0f, animal.modelScale * 0.6f, 0f);
            anchor.transform.localPosition = Vector3.zero;
        }
        else
        {
            float halfHeight = has ? b.extents.y * scale : animal.modelScale * 0.5f;
            anchor.transform.localPosition = new Vector3(0f, halfHeight + animal.modelScale * 0.15f, 0f);
        }
        anchor.AddComponent<FloatAndSpin>();
        if (faceCamera) anchor.AddComponent<ModelLock>().Init(animal.id, animal.modelScale);
        return anchor;
    }

    /// <summary>Bentuk sementara sampai model 3D asli dimasukkan ke AnimalInfo.prefab.</summary>
    private static GameObject CreatePlaceholder(AnimalInfo animal, Transform parent)
    {
        GameObject root = new GameObject(animal.displayName + " (sementara)");
        root.transform.SetParent(parent, false);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(0.6f, 0.45f, 1f);
        body.GetComponent<Renderer>().material.color = animal.placeholderColor;
        Remove(body.GetComponent<Collider>());

        GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tail.transform.SetParent(root.transform, false);
        tail.transform.localPosition = new Vector3(0f, 0f, -0.55f);
        tail.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        tail.transform.localScale = new Vector3(0.3f, 0.3f, 0.08f);
        tail.GetComponent<Renderer>().material.color = animal.placeholderColor * 0.8f;
        Remove(tail.GetComponent<Collider>());

        return root;
    }
}
