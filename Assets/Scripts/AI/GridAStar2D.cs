using System.Collections.Generic;
using UnityEngine;

// 2D Izgara A* Yol Bulma Algoritmasi (CSE 4213 - NPC & Enemy AI Pathfinding).
// Bolumun Tilemap / hucre haritasindan engelleri okur; NPC'lerin duvar ve katlarin etrafindan
// en kisa yolu bulmasini saglar. Scene View'da OnDrawGizmos ile izgarayi ve son yolu cizer.
public class GridAStar2D : MonoBehaviour
{
    public static GridAStar2D Current { get; private set; }   // aktif bolumun A* izgarasina tekil erisim

    public int width { get; private set; }    // izgara genisligi (hucre sayisi)
    public int height { get; private set; }   // izgara yuksekligi (hucre sayisi)
    bool[,] solid;                            // true = kati duvar/zemin (gecilmez hucre)

    // Scene View Gizmo gorunurlugu icin son hesaplanan yol
    readonly List<Vector2> debugLastPath = new List<Vector2>();

    // A* arama dugumu: g = baslangictan maliyet, h = hedefe tahmini mesafe, F = g + h (toplam oncelik).
    class Node
    {
        public int x, y;         // dugumun izgara koordinati
        public float g, h;       // g: gercek adim maliyeti, h: heuristic (tahmini kalan mesafe)
        public float F => g + h; // A* oncelik puani (en kucuk F once secilir)
        public Node parent;      // bu dugume hangi komsudan gelindigi (yolu geri cizmek icin)
    }

    // Bolumdeki '#' karakterlerini kati engel olarak isaretleyip A* izgarasini kurar.
    public static GridAStar2D BuildFromLevel(Level L)
    {
        var go = new GameObject("AStarGrid2D");
        go.transform.SetParent(L.R, false);
        var grid = go.AddComponent<GridAStar2D>();
        grid.width = L.w;
        grid.height = L.h;
        grid.solid = new bool[L.w, L.h];
        for (int x = 0; x < L.w; x++)
            for (int y = 0; y < L.h; y++)
                grid.solid[x, y] = L.g[x, y] == '#';
        Current = grid;
        return grid;
    }

    void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // Koordinatin izgara sinirlari icinde olup olmadigini kontrol eder.
    public bool InBounds(int x, int y) => x >= 0 && x < width && y >= 0 && y < height;

    // Hucrenin yuruyebilir olup olmadigini kontrol eder (statik Tilemap + dinamik kapilar/cam bariyerler).
    public bool IsWalkable(int x, int y, LayerMask dynamicObstacleMask)
    {
        if (!InBounds(x, y)) return false;
        if (solid[x, y]) return false;
        if (dynamicObstacleMask.value != 0)
        {
            Vector2 center = CellCenter(x, y);
            var hit = Physics2D.OverlapBox(center, new Vector2(0.7f, 0.7f), 0f, dynamicObstacleMask);
            if (hit != null && !hit.isTrigger && hit.GetComponent<PlatformEffector2D>() == null)
                return false;
        }
        return true;
    }

    // Dunya konumunu (float) izgara hucre koordinatina (int) cevirir.
    public Vector2Int WorldToCell(Vector2 w) => new Vector2Int(
        Mathf.Clamp(Mathf.FloorToInt(w.x), 0, Mathf.Max(0, width - 1)),
        Mathf.Clamp(Mathf.FloorToInt(w.y), 0, Mathf.Max(0, height - 1))
    );

    // Bir hucrenin dunya merkezini dondurur (NPC hucre ortasina ucar/yurur).
    public Vector2 CellCenter(int x, int y) => new Vector2(x + 0.5f, y + 0.5f);

    // 8 komsu yonu (ilk 4 duz, son 4 capraz) ve adim maliyetleri (duz=1, capraz=kok2).
    static readonly int[] Dx8 = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] Dy8 = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static readonly float[] Cost8 = { 1f, 1f, 1f, 1f, 1.414f, 1.414f, 1.414f, 1.414f };

    // A* arama: baslangic ve hedef dunya konumlari arasinda engellerden kacinan en kisa yolu dondurur.
    public List<Vector2> FindPath(Vector2 startWorld, Vector2 goalWorld, bool allowDiagonal = true, LayerMask dynamicMask = default, int maxExpansions = 400)
    {
        var result = new List<Vector2>();
        if (solid == null || width == 0 || height == 0) return result;

        Vector2Int s = WorldToCell(startWorld);
        Vector2Int g = WorldToCell(goalWorld);
        if (s == g)
        {
            result.Add(goalWorld);
            return result;
        }

        // Hedef blokluysa en yakin acik komsuyu sec
        if (!IsWalkable(g.x, g.y, dynamicMask))
        {
            for (int k = 0; k < 4; k++)
            {
                int nx = g.x + Dx8[k], ny = g.y + Dy8[k];
                if (IsWalkable(nx, ny, dynamicMask)) { g = new Vector2Int(nx, ny); break; }
            }
        }

        // open: incelenecek aday hucreler; closed: maliyeti kesinlesmis hucreler.
        var open = new List<Node>(64);
        var openMap = new Dictionary<int, Node>(64);
        var closed = new HashSet<int>();

        int Key(int x, int y) => y * width + x;
        // Sezgisel fonksiyon (h): capraz aciksa Octile mesafesi, kapaliysa Manhattan mesafesi.
        float Heuristic(int x, int y)
        {
            int dx = Mathf.Abs(x - g.x), dy = Mathf.Abs(y - g.y);
            return allowDiagonal ? (dx + dy) + (1.414f - 2f) * Mathf.Min(dx, dy) : (dx + dy);
        }

        var startNode = new Node { x = s.x, y = s.y, g = 0, h = Heuristic(s.x, s.y) };
        open.Add(startNode);
        openMap[Key(s.x, s.y)] = startNode;

        int dirs = allowDiagonal ? 8 : 4;
        Node best = startNode;
        int expanded = 0;

        while (open.Count > 0 && expanded++ < maxExpansions)
        {
            // En dusuk F maliyetli dugumu sec
            int bestIdx = 0;
            for (int i = 1; i < open.Count; i++)
                if (open[i].F < open[bestIdx].F || (Mathf.Approximately(open[i].F, open[bestIdx].F) && open[i].h < open[bestIdx].h))
                    bestIdx = i;

            Node cur = open[bestIdx];
            open.RemoveAt(bestIdx);
            int curKey = Key(cur.x, cur.y);
            openMap.Remove(curKey);
            closed.Add(curKey);

            if (cur.h < best.h) best = cur;
            if (cur.x == g.x && cur.y == g.y) { best = cur; break; }

            for (int i = 0; i < dirs; i++)
            {
                int nx = cur.x + Dx8[i], ny = cur.y + Dy8[i];
                if (!IsWalkable(nx, ny, dynamicMask)) continue;
                // Capraz geciste kose kesmeyi engelle
                if (i >= 4 && (!IsWalkable(cur.x + Dx8[i], cur.y, dynamicMask) || !IsWalkable(cur.x, cur.y + Dy8[i], dynamicMask)))
                    continue;

                int nk = Key(nx, ny);
                if (closed.Contains(nk)) continue;

                float tentativeG = cur.g + Cost8[i];
                if (openMap.TryGetValue(nk, out var existing))
                {
                    if (tentativeG < existing.g) { existing.g = tentativeG; existing.parent = cur; }
                }
                else
                {
                    var nn = new Node { x = nx, y = ny, g = tentativeG, h = Heuristic(nx, ny), parent = cur };
                    open.Add(nn);
                    openMap[nk] = nn;
                }
            }
        }

        // Yolu geriye dogru olustur
        var trace = best;
        while (trace != null && !(trace.x == s.x && trace.y == s.y))
        {
            result.Add(CellCenter(trace.x, trace.y));
            trace = trace.parent;
        }
        result.Reverse();
        if (result.Count > 0) result[result.Count - 1] = goalWorld;

        debugLastPath.Clear();
        debugLastPath.Add(startWorld);
        debugLastPath.AddRange(result);
        return result;
    }

    // Unity Scene View'da kati hucreleri (kirmizi) ve son A* yolunu (turkuaz) gorsellestirir.
    void OnDrawGizmosSelected()
    {
        if (solid != null)
        {
            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.22f);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    if (solid[x, y]) Gizmos.DrawCube(CellCenter(x, y), new Vector3(0.92f, 0.92f, 0.05f));
        }
        Gizmos.color = Color.cyan;
        for (int i = 0; i < debugLastPath.Count - 1; i++)
            Gizmos.DrawLine(debugLastPath[i], debugLastPath[i + 1]);
    }
}
