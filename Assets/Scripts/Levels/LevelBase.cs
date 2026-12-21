using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Bolum iskeleti: karakter izgarasindan Unity Grid + Tilemap + CompositeCollider2D kurar.
// Ortak kurucular (ataş, mazeret, tabela, bayrak, gokyuzu). Rubrik: Level Design (Tilemap).

// Bolum: karakter izgarasindan (# kati zemin, = tek yonlu kat, ~ murekkep) kurulur. 1 hucre = 1 birim = 16 px.
public partial class Level
{
    public GameObject root;
    public Transform R => root.transform;
    public string name, area;
    public int w, h;
    public char[,] g;
    public Vector2 spawn;
    public string top = "t_ofis_ust", fill = "t_ofis", slab = "t_kat";
    public bool rail;
    public string inkMsg = "Mürekkep denizine düştün.";
    public bool done;
    public Action onRespawn;
    public int atasGot, atasMax;

    public Level(string name, string area, int w, int h)
    {
        this.name = name; this.area = area; this.w = w; this.h = h;
        root = new GameObject(name);
        g = new char[w, h];
        Fill(0, w - 1, 0, h - 1, '.');
    }

    // Karakter izgarasinda dikdortgen bir alani verilen sembolle ('#', '=', '~') doldurur.
    public void Fill(int x0, int x1, int y0, int y1, char c)
    {
        for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                g[x, y] = c;
    }

    static readonly Dictionary<string, Tile> tileCache = new Dictionary<string, Tile>();
    // Sprite adindan Unity Tile nesnesi uretir ve tekrar kullanmak uzere onbellekte saklar.
    static Tile TileOf(string spriteName)
    {
        if (!tileCache.TryGetValue(spriteName, out var t) || t == null)
        {
            t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = Art.S(spriteName);
            t.colliderType = Tile.ColliderType.Grid;
            tileCache[spriteName] = t;
        }
        return t;
    }

    // Karakter izgarasindan Unity Grid, Tilemap, CompositeCollider2D ve 2D A* izgarasini kurar.
    public void Build()
    {
        // CSE 4213 - Level Design: Gercek Unity Grid + Tilemap + CompositeCollider2D ile bolum insasi.
        var gridGo = new GameObject("LevelGrid");
        gridGo.transform.SetParent(R, false);
        var grid = gridGo.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        var groundGo = new GameObject("GroundTilemap");
        groundGo.transform.SetParent(gridGo.transform, false);
        int gLayer = LayerMask.NameToLayer("Ground");
        if (gLayer >= 0) groundGo.layer = gLayer;
        var groundTm = groundGo.AddComponent<Tilemap>();
        groundTm.tileAnchor = Vector3.zero;   // tile sprite'lari sol-alt pivotlu: hucreyle (ve collider'la) birebir ortussun
        var groundTr = groundGo.AddComponent<TilemapRenderer>();
        groundTr.sortingOrder = 0;
        var gRb = groundGo.AddComponent<Rigidbody2D>();
        gRb.bodyType = RigidbodyType2D.Static;
        var gCol = groundGo.AddComponent<TilemapCollider2D>();
        gCol.compositeOperation = Collider2D.CompositeOperation.Merge;
        groundGo.AddComponent<CompositeCollider2D>();

        // Tek yonlu platformlar icin ayri Tilemap gorseli: 0.5 birim yukari kaydirilir, collider'in (y+.5 .. y+1) ustune oturur
        var platGo = new GameObject("PlatformTilemap");
        platGo.transform.SetParent(gridGo.transform, false);
        platGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        var platTm = platGo.AddComponent<Tilemap>();
        platTm.tileAnchor = Vector3.zero;
        var platTr = platGo.AddComponent<TilemapRenderer>();
        platTr.sortingOrder = 1;

        var tTop = TileOf(top);
        var tFill = TileOf(fill);
        var tSlab = TileOf(slab);

        for (int y = 0; y < h; y++)
        {
            int x = 0;
            while (x < w)
            {
                char c = g[x, y];
                int x0 = x;
                while (x < w && g[x, y] == c) x++;
                int len = x - x0;
                if (c == '=') Box(new Vector2(x0 + len / 2f, y + .75f), new Vector2(len, .5f), true);
                else if (c == '~') Zone.Hazard(R, new Rect(x0, y, len, .75f), inkMsg);
            }
            for (int xx = 0; xx < w; xx++)
            {
                char c = g[xx, y];
                if (c == '#') groundTm.SetTile(new Vector3Int(xx, y, 0), y + 1 < h && g[xx, y + 1] == '#' ? tFill : tTop);
                else if (c == '=')
                {
                    platTm.SetTile(new Vector3Int(xx, y, 0), tSlab);
                    if (rail) Art.Put("korkuluk", new Vector2(xx, y + 1), -6, R);
                }
                else if (c == '~')
                {
                    bool surf = y + 1 >= h || g[xx, y + 1] != '~';
                    var sr = Art.Put("t_murekkep0", new Vector2(xx, y), 2, R);
                    if (surf) Anim.Add(sr, Art.Frames("t_murekkep", 2), 2);
                }
            }
        }
        Box(new Vector2(-.5f, h), new Vector2(1, h * 3), false);
        Box(new Vector2(w + .5f, h), new Vector2(1, h * 3), false);
        // CSE 4213 - NPC AI: Bolum izgarasindan 2D A* yol bulma agini kur
        GridAStar2D.BuildFromLevel(this);
    }

    // Kati sinir duvarlari veya PlatformEffector2D kullanan tek yonlu platform collider'i uretir.
    GameObject Box(Vector2 c, Vector2 s, bool oneWay)
    {
        var go = new GameObject(oneWay ? "Kat" : "Zemin");
        go.transform.SetParent(R, false);
        go.transform.position = c;
        int lay = LayerMask.NameToLayer(oneWay ? "OneWay" : "Ground");
        if (lay >= 0) go.layer = lay;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = s;
        if (oneWay)
        {
            col.usedByEffector = true;
            var e = go.AddComponent<PlatformEffector2D>();
            e.useOneWay = true; e.surfaceArc = 170;
        }
        return go;
    }

    public Rect Bounds => new Rect(0, 0, w, h);

    // Toplanabilir atas (koleksiyon) ve mazeret paketi
    public void Atas(float x, float y)
    {
        atasMax++;
        var p = Pickup.Add(R, "atas0", new Vector2(x, y), () => { atasGot++; Game.I.GotAtas(); }, "atas");
        Anim.Add(p.GetComponent<SpriteRenderer>(), Art.Frames("atas", 2), 3);
    }

    public void Ammo(float x, float y)
    {
        var p = Pickup.Add(R, "mazeret", new Vector2(x, y), () => { Game.I.AddAmmo(1); UI.I.Toast("+1 mazeret (F ile at)", 2f, new Color(.30f, .40f, .55f)); }, "parca");
        p.can = () => Game.I.ammo < Game.MaxAmmo;
    }

    // ---------- yardimcilar ----------
    public SpriteRenderer Deco(string s, float x, float y, int order = -3) => Art.Put(s, new Vector2(x, y), order, R);

    public void Label(GameObject g, string text, float y, int size = 16, Color? c = null) =>
        WorldLabel.Add(g, text, new Vector2(0, y), size, c ?? new Color(.92f, .95f, 1f));

    public SpriteRenderer Sign(string sprite, float x, float y, string label, string prompt, params string[] lines)
    {
        var sr = Deco(sprite, x, y, 3);
        if (label != null) Label(sr.gameObject, label, sr.sprite ? sr.sprite.bounds.size.y + .2f : 1.2f);
        Interact.Add(sr.gameObject, prompt, () => UI.I.Talk(lines), (sr.sprite ? sr.sprite.bounds.size.y : 1) + (label != null ? .75f : .25f));
        return sr;
    }

    // Kontrol noktasi (checkpoint) bayragi koyar: gecilince yeni dogus noktasi kaydolur.
    public void Flag(float x, float y)
    {
        var sr = Deco("bayrak_bos", x, y, 2);
        var z = Zone.Make(R, new Rect(x - .6f, y, 1.2f, 2f), "KontrolNoktasi");
        z.enter = p =>
        {
            if (Game.I.checkpoint != new Vector2(x, y))
            {
                sr.sprite = Art.S("bayrak"); Game.I.checkpoint = new Vector2(x, y);
                Sfx.Play("kontrol", .45f);
                Puff.Spawn(new Vector2(x, y + 1.6f), 6, R, UI.Yellow);
                if (Game.I.ammo < 2) Game.I.ammo = 2;
            }
        };
    }

    public void Sky(string sprite)
    {
        var sr = Art.Put(sprite, Vector2.zero, -100, R);
        sr.transform.localScale = new Vector3(90, 1.05f, 1);
        var p = sr.gameObject.AddComponent<Parallax>();
        p.basePos = new Vector2(-11.25f, -5.9f); p.factor = Vector2.one;
    }

    public SpriteRenderer Layer(string sprite, Vector2 pos, Vector2 size, Vector2 factor, int order, float alpha = 1)
    {
        var sr = Art.Put(sprite, pos, order, R);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.color = new Color(1, 1, 1, alpha);
        var p = sr.gameObject.AddComponent<Parallax>();
        p.basePos = pos; p.factor = factor;
        return sr;
    }
}
