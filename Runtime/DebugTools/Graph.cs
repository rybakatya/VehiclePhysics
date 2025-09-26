using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Multi-line time-series graph for uGUI (Canvas).
/// Drop this on a UI object under a Canvas (e.g., UI > Image). Resize via RectTransform.
/// Each Series can auto-sample a Rigidbody's speed or accept manual samples via AddSample(seriesIndex, value).
/// </summary>
///
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class Graph : MaskableGraphic
{
    [Header("Time Window & Y Range")]
    public float historySeconds = 10f;
    public float yMin = 0f;
    public float yMax = 200f;

    [Header("Frame & Grid")]
    public Color bgColor = new Color(0f, 0f, 0f, 0.35f);
    public Color gridColor = new Color(1f, 1f, 1f, 0.12f);
    public Color axisColor = new Color(1f, 1f, 1f, 0.35f);
    [Range(0, 12)] public int gridX = 5;
    [Range(0, 8)] public int gridY = 3;

    [Serializable]
    public class Series
    {
        public string name = "Series";
        public Color lineColor = new Color(0f, 1f, 1f, 0.95f);
        [Range(1f, 6f)] public float lineThickness = 2f;


        [Range(1f, 120f)] public float sampleHz = 30f;
        public bool showMph = true; // if false, m/s

        [NonSerialized] public List<Sample> samples;
        [NonSerialized] public float sampleTimer;
    }

    [Header("Series (add as many as you want)")]
    public List<Series> series = new List<Series> {
        new Series { name = "Speed", lineColor = new Color(0f,1f,1f,0.95f), lineThickness = 2f }
    };

    public struct Sample { public float t, v; }
    const float MpsToMph = 2.23693629f;

    // ---------- Public API ----------
    /// <summary>Add a data point to a specific series (same units as your Y range).</summary>
    public void AddSample(int seriesIndex, float value)
    {
        if (!ValidSeries(seriesIndex)) return;
        EnsureRuntimeInit(series[seriesIndex]);
        series[seriesIndex].samples.Add(new Sample { t = Time.time, v = value });
        SetVerticesDirty();
    }

    /// <summary>Clear samples for a series.</summary>
    public void ClearSeries(int seriesIndex)
    {
        if (!ValidSeries(seriesIndex)) return;
        EnsureRuntimeInit(series[seriesIndex]);
        series[seriesIndex].samples.Clear();
        SetVerticesDirty();
    }

    /// <summary>Set global Y range and refresh.</summary>
    public void SetYRange(float min, float max)
    {
        yMin = min; yMax = Mathf.Max(min + 1f, max);
        SetVerticesDirty();
    }

    // ---------- Unity ----------
    protected override void OnEnable()
    {
        base.OnEnable();
        // Ensure runtime lists exist
        foreach (var s in series)
            EnsureRuntimeInit(s);

        SetAllDirty();
    }

    void Update()
    {
        float dt = Time.deltaTime;

        
        // Trim history
        float cutoff = Time.time - Mathf.Max(0.5f, historySeconds);
        foreach (var s in series)
        {
            if (s.samples == null || s.samples.Count == 0) continue;
            int start = 0;
            while (start < s.samples.Count && s.samples[start].t < cutoff) start++;
            if (start > 0) s.samples.RemoveRange(0, start);
        }

        // Redraw
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (r.width <= 1f || r.height <= 1f) return;

        // Background + frame
        AddRectQuad(vh, r, bgColor);
        DrawGrid(vh, r);
        DrawBorder(vh, r);

        // Plot each series
        float t0 = Mathf.Max(0f, Time.time - historySeconds);
        for (int sIdx = 0; sIdx < series.Count; sIdx++)
        {
            var s = series[sIdx];
            if (s.samples == null || s.samples.Count < 2) continue;

            // Build line segments
            Vector2 prev = MapToRect(s.samples[0], t0, r);
            for (int i = 1; i < s.samples.Count; i++)
            {
                Vector2 p = MapToRect(s.samples[i], t0, r);

                // Quick horizontal cull
                if ((prev.x >= r.xMin - 1f || p.x >= r.xMin - 1f) &&
                    (prev.x <= r.xMax + 1f || p.x <= r.xMax + 1f))
                {
                    AddLineQuad(vh, prev, p, s.lineThickness, s.lineColor);
                }
                prev = p;
            }
        }
    }

    // ---------- Helpers ----------
    bool ValidSeries(int index) => index >= 0 && index < series.Count;

    void EnsureRuntimeInit(Series s)
    {
        if (s.samples == null) s.samples = new List<Sample>(1024);
    }

    void DrawGrid(VertexHelper vh, Rect r)
    {
        // Vertical (time)
        for (int i = 1; i < Mathf.Max(0, gridX); i++)
        {
            float nx = i / (float)gridX;
            float x = Mathf.Lerp(r.xMin, r.xMax, nx);
            AddLineQuad(vh, new Vector2(x, r.yMin), new Vector2(x, r.yMax), 1f, gridColor);
        }
        // Horizontal (values)
        for (int i = 1; i < Mathf.Max(0, gridY); i++)
        {
            float ny = i / (float)gridY;
            float y = Mathf.Lerp(r.yMin, r.yMax, ny);
            AddLineQuad(vh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), 1f, gridColor);
        }
    }

    void DrawBorder(VertexHelper vh, Rect r)
    {
        AddLineQuad(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), 1f, axisColor);
        AddLineQuad(vh, new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), 1f, axisColor);
        AddLineQuad(vh, new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), 1f, axisColor);
        AddLineQuad(vh, new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), 1f, axisColor);
    }

    Vector2 MapToRect(Sample s, float t0, Rect r)
    {
        float nx = Mathf.InverseLerp(0f, historySeconds, s.t - t0);
        float ny = Mathf.InverseLerp(yMin, yMax, s.v);
        float x = Mathf.Lerp(r.xMin, r.xMax, nx);
        float y = Mathf.Lerp(r.yMin, r.yMax, ny);
        return new Vector2(x, y);
    }

    void AddRectQuad(VertexHelper vh, Rect rect, Color c)
    {
        var col = (Color32)c;
        int i0 = vh.currentVertCount;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), col, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), col, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), col, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), col, Vector2.zero);
        vh.AddTriangle(i0 + 0, i0 + 1, i0 + 2);
        vh.AddTriangle(i0 + 0, i0 + 2, i0 + 3);
    }

    void AddLineQuad(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color c)
    {
        var col = (Color32)c;
        Vector2 dir = b - a;
        float len = dir.magnitude;
        if (len <= Mathf.Epsilon) return;
        dir /= len;
        Vector2 n = new Vector2(-dir.y, dir.x);
        float half = thickness * 0.5f;
        Vector2 off = n * half;

        Vector3 v0 = a - off;
        Vector3 v1 = a + off;
        Vector3 v2 = b + off;
        Vector3 v3 = b - off;

        int i0 = vh.currentVertCount;
        vh.AddVert(v0, col, Vector2.zero);
        vh.AddVert(v1, col, Vector2.zero);
        vh.AddVert(v2, col, Vector2.zero);
        vh.AddVert(v3, col, Vector2.zero);
        vh.AddTriangle(i0 + 0, i0 + 1, i0 + 2);
        vh.AddTriangle(i0 + 0, i0 + 2, i0 + 3);
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        if (yMax <= yMin) yMax = yMin + 1f;
        if (historySeconds < 0.5f) historySeconds = 0.5f;
        if (series != null)
        {
            foreach (var s in series) if (s != null) EnsureRuntimeInit(s);
        }
        SetVerticesDirty();
    }
#endif
}
