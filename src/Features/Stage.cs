using Il2CppInterop.Runtime.InteropTypes.Arrays;

public sealed partial class Nightshift
{
    Light stageLight;
    GameObject stagePieces;
    Material stagePaint;
    Mesh stageMesh;
    Il2CppStructArray<V> stageVertices;
    const int RainCount = 64, RingCount = 32;

    void ReleaseStage()
    {
        if (stageLight) O.Destroy(stageLight.gameObject);
        if (stagePieces) O.Destroy(stagePieces);
        if (stageMesh) O.Destroy(stageMesh);
        if (stagePaint) O.Destroy(stagePaint);
        stagePieces = null;
        stageLight = null;
        stagePaint = null;
        stageMesh = null;
        stageVertices = null;
    }

    void BuildStage()
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (!shader) shader = Shader.Find("UI/Default");
        if (!shader) throw new InvalidOperationException("No vertex colour shader");
        stagePieces = new GameObject("Nightshift · Stage");
        stageMesh = new Mesh();
        stageMesh.MarkDynamic();
        stagePaint = new Material(shader);
        stagePieces.AddComponent<MeshFilter>().sharedMesh = stageMesh;
        var renderer = stagePieces.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = stagePaint;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        int count = RainCount + RingCount;
        stageVertices = new Il2CppStructArray<V>(4 * count);
        var colors = new Il2CppStructArray<Color>(4 * count);
        var faces = new Il2CppStructArray<int>(6 * count);
        for (int i = 0; i < count; i++)
        {
            float hue = i < RainCount ? (i * 13 % 31) / 31f : (i - RainCount) / (float)RingCount;
            Color color = Color.HSVToRGB(hue, .73f, 1);
            int k = i * 4;
            for (int j = 0; j < 4; j++) colors[k + j] = color;
            int n = i * 6;
            faces[n] = k; faces[n + 1] = k + 1; faces[n + 2] = k + 2;
            faces[n + 3] = k; faces[n + 4] = k + 2; faces[n + 5] = k + 3;
        }
        stageMesh.vertices = stageVertices;
        stageMesh.colors = colors;
        stageMesh.triangles = faces;
    }

    void StageQuad(int i, V center, V a, V b)
    {
        int k = i * 4;
        stageVertices[k] = center - a - b;
        stageVertices[k + 1] = center - a + b;
        stageVertices[k + 2] = center + a + b;
        stageVertices[k + 3] = center + a - b;
    }

    void StageTick()
    {
        V origin = granny.transform.position;
        bool rain = On(Opt.Confetti), ring = On(Opt.Ring);
        if (On(Opt.Spot))
        {
            if (!stageLight) stageLight = AddLamp("Nightshift · Spotlight", LightType.Spot);
            stageLight.transform.position = origin + V.up * (7.2f * gSize);
            stageLight.transform.rotation = Quaternion.Euler(90, 0, 0);
            stageLight.spotAngle = 65;
            stageLight.range = 11 * gSize;
            stageLight.intensity = 5.2f;
            stageLight.color = new Color(1, .84f, .66f);
            stageLight.enabled = true;
        }
        else if (stageLight) stageLight.enabled = false;

        if (!rain && !ring)
        {
            if (stagePieces && stagePieces.activeSelf) stagePieces.SetActive(false);
            return;
        }
        try
        {
            if (!stagePieces) BuildStage();
            if (!stagePieces.activeSelf) stagePieces.SetActive(true);
            stagePieces.transform.position = origin;
            stagePieces.transform.localScale = V.one * gSize;
            float seconds = Time.unscaledTime;
            for (int i = 0; i < RainCount; i++)
            {
                if (!rain) { StageQuad(i, V.zero, V.zero, V.zero); continue; }
                float phase = i * 2.39996f;
                float age = Mathf.Repeat(i * .618034f + seconds * (.28f + i % 7 * .031f), 1);
                float drift = phase + .22f * MathF.Sin(phase + 7 * age);
                float radius = 1.14f + i % 11 * .131f + .38f * age;
                V point = new V(MathF.Cos(drift) * radius, 6.35f * (1 - age), MathF.Sin(drift) * radius);
                float scale = Math.Min(1, Math.Min(age, 1 - age) * 12);
                var turn = Quaternion.Euler(360 * age + i * 61, phase * 57, age * 660 + 47 * i);
                StageQuad(i, point, turn * V.right * (.058f * scale), turn * V.up * (.115f * scale));
            }
            for (int i = 0; i < RingCount; i++)
            {
                if (!ring) { StageQuad(i + RainCount, V.zero, V.zero, V.zero); continue; }
                float a = seconds * .94f + i * 2 * MathF.PI / RingCount;
                float radius = 2.20f + .09f * MathF.Sin(danceBeat * 2 * MathF.PI);
                V radial = new V(MathF.Cos(a), 0, MathF.Sin(a));
                var center = radial * radius + V.up * .092f;
                StageQuad(i + RainCount, center, radial * .084f, V.Cross(V.up, radial) * .19f);
            }
            stageMesh.vertices = stageVertices;
            stageMesh.RecalculateBounds();
        }
        catch (Exception ex)
        {
            flags.Remove(Opt.Confetti);
            flags.Remove(Opt.Ring);
            ReleaseStage();
            LoggerInstance.Warning("Stage: " + ex.Message);
            Toast("Эффект недоступен для этой версии игры");
        }
    }
}
