using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// ──────────────────────────────────────────────────────────────────────────────
// StarlineGraphic  –  draws mouse-reactive constellation lines inside the Canvas
// URP-safe: uses UGUI mesh generation (no GL / Camera hooks needed)
// ──────────────────────────────────────────────────────────────────────────────
[RequireComponent(typeof(CanvasRenderer))]
public class StarlineGraphic : Graphic
{
    public Transform[]  stars;
    public Camera       cam;
    public float        connectDist = 145f;   // canvas units
    public float        cursorReach = 210f;
    public float        lineWidth   = 1.4f;

    static readonly Color LineCol   = new Color(0.62f, 0.86f, 1.00f, 1f);
    static readonly Color CursorCol = new Color(0.40f, 0.80f, 1.00f, 1f);
    static readonly Color NoneCol   = new Color(0,0,0,0);

    // Called every frame via SetVerticesDirty
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (stars == null || cam == null) return;

        // To map World Space -> Screen Space Overlay perfectly:
        // 1. Convert world position to screen pixel coordinates
        // 2. Convert screen pixel coordinates to local RectTransform coordinates
        var sp = new Vector2[stars.Length];
        for (int i = 0; i < stars.Length; i++)
        {
            if (!stars[i]) continue;
            Vector2 screenPoint = cam.WorldToScreenPoint(stars[i].position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, screenPoint, null, out sp[i]);
        }

        // Mouse is already in screen pixel coordinates
        Vector2 mouse;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, Input.mousePosition, null, out mouse);

        for (int i = 0; i < stars.Length; i++)
        {
            if (!stars[i]) continue;

            // Star → cursor line
            float dc = Vector2.Distance(sp[i], mouse);
            if (dc < cursorReach)
            {
                float a = Mathf.Pow(1f - dc / cursorReach, 1.6f);
                AddLine(vh, sp[i], mouse,
                    new Color(CursorCol.r, CursorCol.g, CursorCol.b, a * .90f),
                    new Color(CursorCol.r, CursorCol.g, CursorCol.b, a * .04f));
            }

            // Star → nearby stars
            for (int j = i + 1; j < stars.Length; j++)
            {
                if (!stars[j]) continue;
                float d = Vector2.Distance(sp[i], sp[j]);
                if (d < connectDist)
                {
                    float a = Mathf.Pow(1f - d / connectDist, 2.2f) * .42f;
                    var c = new Color(LineCol.r, LineCol.g, LineCol.b, a);
                    AddLine(vh, sp[i], sp[j], c, c);
                }
            }
        }
    }

    void AddLine(VertexHelper vh, Vector2 a, Vector2 b, Color ca, Color cb)
    {
        if (a == b) return;
        var dir  = (b - a).normalized;
        var perp = new Vector2(-dir.y, dir.x) * (lineWidth * 0.5f);
        int idx  = vh.currentVertCount;
        vh.AddVert(a + perp, ca, Vector2.zero);
        vh.AddVert(a - perp, ca, Vector2.zero);
        vh.AddVert(b - perp, cb, Vector2.zero);
        vh.AddVert(b + perp, cb, Vector2.zero);
        vh.AddTriangle(idx, idx+1, idx+2);
        vh.AddTriangle(idx, idx+2, idx+3);
    }

    void Update()
    {
        if (Application.isPlaying) SetVerticesDirty();
    }
}

// ──────────────────────────────────────────────────────────────────────────────
// CosmicMainMenuGenerator  –  right-click → "BUILD COSMIC MENU" to build scene
// ──────────────────────────────────────────────────────────────────────────────
[DisallowMultipleComponent]
public class CosmicMainMenuGenerator : MonoBehaviour
{
    [Header("Scene Routing")]
    public string playSceneName     = "SampleScene 1";
    public string settingsSceneName = "Settings";

    [Header("Audio")]
    public AudioClip bgMusic;
    [Range(0f,1f)] public float musicVolume = 0.55f;

    [Header("Visuals")]
    [Range(0.10f,0.80f)] public float nebulaBrightness = 0.22f;
    [Range(0.05f,0.50f)] public float nebulaStrength   = 0.18f;
    [Range(30,100)]      public int   starCount         = 55;
    [Range(80f,280f)]    public float connectDist       = 145f;
    [Range(120f,320f)]   public float cursorReach       = 210f;
    public bool showShootingStars = true;
    public bool showSpaceDust     = true;

    // Serialised refs
    [Header("Generated — do not edit")]
    [SerializeField] Canvas          _canvas;
    [SerializeField] CanvasGroup     _masterCG;
    [SerializeField] StarlineGraphic _starlineGfx;
    [SerializeField] Transform[]     _starDots;
    [SerializeField] LineRenderer[]  _shooters;
    [SerializeField] RectTransform[] _titleRects;
    [SerializeField] TMP_Text[]      _titleTexts;
    [SerializeField] RectTransform[] _btnRects;
    [SerializeField] Image[]         _btnBgs;
    [SerializeField] Image[]         _btnBorders;
    [SerializeField] TMP_Text[]      _btnLabels;
    [SerializeField] Color[]         _btnAccents;
    [SerializeField] RectTransform   _settingsPanel;
    [SerializeField] Slider          _volSlider;
    [SerializeField] TMP_Text        _volValueText; // shows live % display
    
    // Palette (matched to game art: deep teal void, pink planet, icy blue, gold)
    static readonly Color Void   = new Color(0.003f,0.006f,0.022f,1);   // near-black deep teal
    static readonly Color Pink   = new Color(0.78f,0.40f,0.82f,1);      // mauve planet glow
    static readonly Color Teal   = new Color(0.20f,0.78f,0.88f,1);      // icy blue water
    static readonly Color Gold   = new Color(0.97f,0.78f,0.18f,1);      // warm star gold
    static readonly Color Ice    = new Color(0.72f,0.92f,1.00f,1);      // crystal white-blue
    static readonly Color Purple = new Color(0.30f,0.08f,0.52f,1);      // purple rock shadow
    static readonly Color Crimson= new Color(0.90f,0.20f,0.35f,1);      // quit button red
    static readonly Color BtnBg  = new Color(0.04f,0.08f,0.18f,0.96f); // dark blue-teal panel
    static readonly Color BtnHov = new Color(0.08f,0.16f,0.32f,0.98f); // lighter teal hover

    // Runtime
    Camera  _cam;
    AudioSource _audioSource;
    Vector3[] _starVelocities;
    float[]   _hoverT;
    float[]   _starTwinkle;
    bool      _ready;
    bool      _inSettings;

    // ══════════════════════════════════════════════════════════
    //  BUILDER
    // ══════════════════════════════════════════════════════════
    [ContextMenu("🌌  BUILD COSMIC MENU  (run this first)")]
    void Build()
    {
        transform.position = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        var starList  = new List<Transform>();
        var shootList = new List<LineRenderer>();
        var tRects    = new List<RectTransform>();
        var tTexts    = new List<TMP_Text>();
        var bRects    = new List<RectTransform>();
        var bBgs      = new List<Image>();
        var bBds      = new List<Image>();
        var bLbls     = new List<TMP_Text>();
        var bAccs     = new List<Color>();

        ConfigCamera();

        var world = Go("[ World ]", transform).transform;
        world.localPosition = Vector3.zero;

        BldNebula(world);
        if (showSpaceDust) BldDust(world);
        BldStarField(world, starList);
        if (showShootingStars) BldShooters(world, shootList);
        BldUI(tRects, tTexts, bRects, bBgs, bBds, bLbls, bAccs);
        EnsureEventSystem();

        _starDots   = starList.ToArray();
        _shooters   = shootList.ToArray();
        _titleRects = tRects.ToArray();  _titleTexts = tTexts.ToArray();
        _btnRects   = bRects.ToArray();  _btnBgs     = bBgs.ToArray();
        _btnBorders = bBds.ToArray();    _btnLabels  = bLbls.ToArray();
        _btnAccents = bAccs.ToArray();
        
        MkSettingsPanel(_canvas.transform);

        // Wire StarlineGraphic now stars are known
        if (_starlineGfx)
        { _starlineGfx.stars       = _starDots;
          _starlineGfx.connectDist  = connectDist;
          _starlineGfx.cursorReach  = cursorReach; }

#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager
            .MarkSceneDirty(SceneManager.GetActiveScene());
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log("[CosmicMenu] ✅ Built — Ctrl+S then Play.");
    }

    // ─── Camera ───────────────────────────────────────────────
    void ConfigCamera()
    {
        var c = Camera.main; if (!c) return;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Void;
        c.orthographic = true;
        c.orthographicSize = 540f;
        c.transform.position = new Vector3(0,0,-10);
        c.nearClipPlane = 0.01f; c.farClipPlane = 200f;
    }

    // ─── Nebula Background ────────────────────────────────────
    void BldNebula(Transform par)
    {
        var s = Shader.Find("Custom/CosmicNebulaBackground");
        if (!s){Debug.LogWarning("[CosmicMenu] Shader missing.");return;}
        var mat = new Material(s){name="NebulaMat"};
        mat.SetFloat("_Brightness", nebulaBrightness);
        mat.SetFloat("_NebulaStr",  nebulaStrength);
        mat.SetFloat("_TimeScale",  0.038f);
        mat.SetFloat("_NoiseScale", 2.2f);
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        DestroyImmediate(go.GetComponent<MeshCollider>());
        go.name="NebulaBG"; go.transform.SetParent(par,false);
        go.transform.localPosition = new Vector3(0,0,9);
        go.transform.localScale    = new Vector3(6000,6000,1);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // ─── Space Dust ───────────────────────────────────────────
    void BldDust(Transform par)
    {
        Dust(par,"DustP",70,Purple,new Color(.5f,.1f,.9f,.18f),.28f,.022f,.048f);
        Dust(par,"DustT",48,Teal,  new Color(.1f,.7f,1f, .14f),.20f,.016f,.040f);
    }

    void Dust(Transform par,string nm,int cnt,Color c1,Color c2,float spd,float s0,float s1)
    {
        var go=Go(nm,par); go.transform.localPosition=new Vector3(0,0,2);
        var ps=go.AddComponent<ParticleSystem>();
        var m=ps.main; m.loop=true;
        m.simulationSpace=ParticleSystemSimulationSpace.World;
        m.maxParticles=cnt;
        m.startLifetime =new ParticleSystem.MinMaxCurve(12,24);
        m.startSpeed    =new ParticleSystem.MinMaxCurve(spd*.12f,spd);
        m.startSize     =new ParticleSystem.MinMaxCurve(s0*1080*.01f,s1*1080*.01f);
        m.startColor    =new ParticleSystem.MinMaxGradient(c1,c2);
        m.gravityModifier=0;
        var em=ps.emission; em.rateOverTime=cnt/16f;
        var sh=ps.shape; sh.enabled=true;
        sh.shapeType=ParticleSystemShapeType.Rectangle;
        sh.scale=new Vector3(1920,1080,1);
        var vel=ps.velocityOverLifetime; vel.enabled=true;
        vel.x=new ParticleSystem.MinMaxCurve(-spd*.15f,spd*.15f);
        vel.y=new ParticleSystem.MinMaxCurve(-spd*.25f,spd*.06f);
        vel.z=new ParticleSystem.MinMaxCurve(0f,0f);
        var cl=ps.colorOverLifetime; cl.enabled=true;
        var g=new Gradient();
        g.SetKeys(new GradientColorKey[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                  new GradientAlphaKey[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.85f,.15f),new GradientAlphaKey(.85f,.85f),new GradientAlphaKey(0,1)});
        cl.color=g;
        var pr=ps.GetComponent<ParticleSystemRenderer>();
        pr.sortingOrder=1; pr.renderMode=ParticleSystemRenderMode.Billboard;
        pr.material=AMat(c1); ps.Play();
    }

    // ─── Floating Star Field ──────────────────────────────────
    void BldStarField(Transform par, List<Transform> stars)
    {
        var root=Go("StarField",par).transform; root.localPosition=Vector3.zero;
        // We just store positions – sprites assigned at runtime (not saveable)
        for(int i=0;i<starCount;i++)
        {
            var go=Go($"S{i}",root);
            go.transform.localPosition=new Vector3(
                Random.Range(-920f,920f), Random.Range(-500f,500f), -.3f);
            stars.Add(go.transform);
        }
    }

    // ─── Shooting Stars ───────────────────────────────────────
    void BldShooters(Transform par,List<LineRenderer> list)
    {
        var mat=AMat(Color.white);
        for(int i=0;i<3;i++)
        { var go=Go($"Shoot{i}",par);
          var lr=go.AddComponent<LineRenderer>();
          lr.useWorldSpace=true;lr.positionCount=2;lr.material=mat;
          lr.startWidth=2f;lr.endWidth=0;lr.sortingOrder=5;lr.enabled=false;
          list.Add(lr);}
    }

    // ─── UI Canvas ────────────────────────────────────────────
    void BldUI(List<RectTransform> tR,List<TMP_Text> tT,
               List<RectTransform> bR,List<Image> bBg,
               List<Image> bBd,List<TMP_Text> bLb,List<Color> bAc)
    {
        var cGO=Go("UICanvas",transform);
        _canvas=cGO.AddComponent<Canvas>();
        _canvas.renderMode=RenderMode.ScreenSpaceOverlay; _canvas.sortingOrder=10;
        var sc=cGO.AddComponent<CanvasScaler>();
        sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution=new Vector2(1920,1080);
        sc.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        sc.matchWidthOrHeight=0.5f;
        cGO.AddComponent<GraphicRaycaster>();
        _masterCG=cGO.AddComponent<CanvasGroup>(); _masterCG.alpha=1;

        // Background star-line graphic (behind everything)
        var slGO=new GameObject("StarLines");
        slGO.transform.SetParent(cGO.transform,false);
        _starlineGfx=slGO.AddComponent<StarlineGraphic>();
        _starlineGfx.color=Color.white;
        _starlineGfx.raycastTarget=false;
        _starlineGfx.material = new Material(Shader.Find("UI/Default"));
        var slRT=slGO.GetComponent<RectTransform>();
        slRT.anchorMin=Vector2.zero; slRT.anchorMax=Vector2.one;
        slRT.sizeDelta=Vector2.zero; slRT.anchoredPosition=Vector2.zero;
        slGO.transform.SetAsFirstSibling();

        var ct=cGO.transform;
        MkTitle(ct,tR,tT); MkTagline(ct); MkDivider(ct);
        MkButtons(ct,bR,bBg,bBd,bLb,bAc); MkFooter(ct);
    }

    void MkTitle(Transform p,List<RectTransform> r,List<TMP_Text> t)
    {
        var fa = Resources.Load<TMP_FontAsset>("monogram-extended SDF")
              ?? Resources.Load<TMP_FontAsset>("Graphics/monogram-extended SDF")
              ?? Resources.Load<TMP_FontAsset>("ThaleahFat_TTF SDF");

        {var rt=R("T_COSMIC",p,new Vector2(0,248),new Vector2(920,162));
         var tx=rt.gameObject.AddComponent<TextMeshProUGUI>();
         if(fa) tx.font=fa;
         tx.text="COSMIC";tx.fontSize=148;tx.fontStyle=FontStyles.Bold;
         tx.alignment=TextAlignmentOptions.Center;tx.enableVertexGradient=true;
         tx.colorGradient=new VertexGradient(Ice, Teal, new Color(.50f,.82f,1f), new Color(.18f,.62f,.82f));
         tx.outlineColor=new Color(0.10f,0.25f,0.55f,.70f);tx.outlineWidth=0.18f;
         r.Add(rt);t.Add(tx);}
        {var rt=R("T_MEOWS",p,new Vector2(0,106),new Vector2(920,144));
         var tx=rt.gameObject.AddComponent<TextMeshProUGUI>();
         if(fa) tx.font=fa;
         tx.text="MEOWS";tx.fontSize=122;tx.fontStyle=FontStyles.Bold;
         tx.alignment=TextAlignmentOptions.Center;tx.enableVertexGradient=true;
         tx.colorGradient=new VertexGradient(new Color(1f,.92f,.50f),Gold,Pink,new Color(.82f,.32f,.72f));
         tx.outlineColor=new Color(Pink.r,Pink.g,Pink.b,.50f);tx.outlineWidth=0.16f;
         r.Add(rt);t.Add(tx);}
    }

    void MkTagline(Transform p)
    { var r=R("Tagline",p,new Vector2(0,14),new Vector2(740,46));
      var fa = Resources.Load<TMP_FontAsset>("monogram-extended SDF")
            ?? Resources.Load<TMP_FontAsset>("Graphics/monogram-extended SDF");
      var t=r.gameObject.AddComponent<TextMeshProUGUI>();
      if(fa) t.font=fa;
      t.text="A COSMIC CAT ADVENTURE";
      t.fontSize=22;t.alignment=TextAlignmentOptions.Center;
      t.color=new Color(Teal.r,Teal.g,Teal.b,.80f);t.characterSpacing=7;}

    void MkDivider(Transform p)
    { // Double divider lines (pixel-art style)
      var r1=R("Div1",p,new Vector2(0,-28),new Vector2(480,2));
      r1.gameObject.AddComponent<Image>().color=new Color(Teal.r,Teal.g,Teal.b,.40f);
      var r2=R("Div2",p,new Vector2(0,-32),new Vector2(480,1));
      r2.gameObject.AddComponent<Image>().color=new Color(Ice.r,Ice.g,Ice.b,.14f);}

    void MkButtons(Transform p,List<RectTransform> rects,List<Image> bgs,
                   List<Image> bds,List<TMP_Text> lbls,List<Color> accs)
    {
        string[] lb={"PLAY","SETTINGS","QUIT"};
        Color[]  ac={Gold, Teal, Crimson};
        float[]  hs={76f, 67f, 58f};
        float[]  ys={-88f,-178f,-255f};
        for(int i=0;i<3;i++)
        { var rt=OBtn(p,lb[i],ac[i],510f,hs[i],out var bg,out var bd,out var lbl);
          rt.anchoredPosition=new Vector2(0,ys[i]);
          rects.Add(rt);bgs.Add(bg);bds.Add(bd);lbls.Add(lbl);accs.Add(ac[i]);}
    }

    RectTransform OBtn(Transform p,string label,Color accent,float w,float h,
                       out Image bg,out Image bdr,out TMP_Text lbl)
    {
        var go=Go(label.Trim(),p);
        var rt=go.AddComponent<RectTransform>(); AC(rt); rt.sizeDelta=new Vector2(w,h);
        go.AddComponent<CanvasGroup>();

        // Outer accent glow - stronger to match game's glowing planet style
        var glGO=Go("Glow",rt);var glRT=glGO.AddComponent<RectTransform>();FL(glRT);
        glRT.offsetMin=new Vector2(-6,-6);glRT.offsetMax=new Vector2(6,6);
        var gl=glGO.AddComponent<Image>();
        gl.color=new Color(accent.r,accent.g,accent.b,.25f);gl.raycastTarget=false;

        // Border — pixel-art 2px solid border
        var bdGO=Go("Border",rt);var bdRT=bdGO.AddComponent<RectTransform>();FL(bdRT);
        bdRT.offsetMin=new Vector2(-2,-2);bdRT.offsetMax=new Vector2(2,2);
        bdr=bdGO.AddComponent<Image>();
        bdr.color=new Color(accent.r,accent.g,accent.b,.70f);bdr.raycastTarget=false;

        // Inner BG — teal-dark, matching panel style
        var bgGO=Go("BG",rt);var bgRT=bgGO.AddComponent<RectTransform>();FL(bgRT);
        bg=bgGO.AddComponent<Image>();bg.color=BtnBg;

        // Top pixel highlight (1px line, pixel-art style)
        var shGO=Go("Shine",rt);var shRT=shGO.AddComponent<RectTransform>();
        shRT.anchorMin=new Vector2(0,1);shRT.anchorMax=new Vector2(1,1);
        shRT.pivot=new Vector2(.5f,1);shRT.sizeDelta=new Vector2(0,2);shRT.anchoredPosition=Vector2.zero;
        var sh=shGO.AddComponent<Image>();sh.color=new Color(1,1,1,.15f);sh.raycastTarget=false;

        // Bottom pixel shadow line
        var sdGO=Go("Shadow",rt);var sdRT=sdGO.AddComponent<RectTransform>();
        sdRT.anchorMin=new Vector2(0,0);sdRT.anchorMax=new Vector2(1,0);
        sdRT.pivot=new Vector2(.5f,0);sdRT.sizeDelta=new Vector2(0,2);sdRT.anchoredPosition=Vector2.zero;
        var sd=sdGO.AddComponent<Image>();sd.color=new Color(0,0,0,.35f);sd.raycastTarget=false;

        // Label -- apply game font
        var lGO=Go("Label",rt);var lRT=lGO.AddComponent<RectTransform>();FL(lRT);
        lbl=lGO.AddComponent<TextMeshProUGUI>();
        var fa2 = Resources.Load<TMP_FontAsset>("monogram-extended SDF")
               ?? Resources.Load<TMP_FontAsset>("Graphics/monogram-extended SDF");
        if(fa2) lbl.font=fa2;
        lbl.text=label;lbl.fontStyle=FontStyles.Bold;
        lbl.fontSize=Mathf.Lerp(24,30,(h-58f)/18f);
        lbl.alignment=TextAlignmentOptions.Center;
        lbl.color=new Color(.90f,.94f,1f,1);lbl.characterSpacing=8;

        glGO.transform.SetAsFirstSibling();bdGO.transform.SetSiblingIndex(1);
        bgGO.transform.SetSiblingIndex(2);shGO.transform.SetSiblingIndex(3);

        // Add invisible Graphic to root to receive raycasts for the Button component
        var rootGfx = go.AddComponent<Image>();
        rootGfx.color = new Color(0,0,0,0);
        var btn = go.AddComponent<Button>();
        btn.targetGraphic=bg;
        return rt;
    }

    void MkFooter(Transform p)
    { var r=new GameObject("Footer").AddComponent<RectTransform>();
      r.SetParent(p,false);
      r.anchorMin=new Vector2(0,0);r.anchorMax=new Vector2(1,0);
      r.anchoredPosition=new Vector2(0,26);r.sizeDelta=new Vector2(0,36);
      var fa = Resources.Load<TMP_FontAsset>("monogram-extended SDF")
             ?? Resources.Load<TMP_FontAsset>("Graphics/monogram-extended SDF");
      var t=r.gameObject.AddComponent<TextMeshProUGUI>();
      if(fa) t.font=fa;
      t.text="MADE WITH LOVE AT A GAME JAM";t.fontSize=18;
      t.alignment=TextAlignmentOptions.Center;
      t.color=new Color(Ice.r,Ice.g,Ice.b,.30f);t.characterSpacing=5;}

    void MkSettingsPanel(Transform p)
    {
        var fa = Resources.Load<TMP_FontAsset>("monogram-extended SDF")
              ?? Resources.Load<TMP_FontAsset>("Graphics/monogram-extended SDF");
        
        var go=Go("SettingsPanel",p);
        _settingsPanel=go.AddComponent<RectTransform>(); AC(_settingsPanel);
        _settingsPanel.sizeDelta=new Vector2(510,67);
        _settingsPanel.anchoredPosition=new Vector2(0,-178);
        var cg=go.AddComponent<CanvasGroup>(); cg.alpha=0; cg.interactable=false; cg.blocksRaycasts=false;
        var panBg=go.AddComponent<Image>(); panBg.color=new Color(0.04f,0.08f,0.18f,.97f);
        panBg.raycastTarget=false;
        
        var cGO=Go("Content",_settingsPanel); var cRT=cGO.AddComponent<RectTransform>(); FL(cRT);

        // Title
        var tGO=R("Title",cRT,new Vector2(0,140),new Vector2(440,54));
        var t=tGO.gameObject.AddComponent<TextMeshProUGUI>();
        if(fa) t.font=fa;
        t.text="SETTINGS"; t.fontStyle=FontStyles.Bold; t.fontSize=38;
        t.alignment=TextAlignmentOptions.Center; t.color=Teal; t.characterSpacing=12;
        var dv=R("TitleDiv",cRT,new Vector2(0,108),new Vector2(380,2));
        dv.gameObject.AddComponent<Image>().color=new Color(Teal.r,Teal.g,Teal.b,.45f);

        // Volume label and percentage
        var vL=R("VolLbl",cRT,new Vector2(-120,50),new Vector2(80,36));
        var vt=vL.gameObject.AddComponent<TextMeshProUGUI>();
        if(fa) vt.font=fa;
        vt.text="MUSIC"; vt.fontSize=22; vt.fontStyle=FontStyles.Bold;
        vt.color=new Color(Ice.r,Ice.g,Ice.b,.85f); vt.alignment=TextAlignmentOptions.Center;
        var vV=R("VolVal",cRT,new Vector2(170,50),new Vector2(60,36));
        var vvt=vV.gameObject.AddComponent<TextMeshProUGUI>();
        if(fa) vvt.font=fa;
        vvt.text=Mathf.RoundToInt(musicVolume*100)+"%"; vvt.fontSize=22;
        vvt.color=Gold; vvt.alignment=TextAlignmentOptions.Center;

        // Slider — all visual-only layers are raycastTarget=false; only Handle is true
        var sGO=Go("Slider",cRT); var sRT=sGO.AddComponent<RectTransform>(); AC(sRT);
        sRT.anchoredPosition=new Vector2(20,10); sRT.sizeDelta=new Vector2(360,24);
        var bgR=R("Bg",sRT,Vector2.zero,new Vector2(0,8)); FL(bgR);
        var bgImg=bgR.gameObject.AddComponent<Image>(); bgImg.color=new Color(0.10f,0.15f,0.28f,1f);
        bgImg.raycastTarget=false;
        var bdR=R("BgBorder",sRT,Vector2.zero,Vector2.zero); FL(bdR);
        bdR.offsetMin=new Vector2(-1,-1);bdR.offsetMax=new Vector2(1,1);
        var bdImg=bdR.gameObject.AddComponent<Image>(); bdImg.color=new Color(Teal.r,Teal.g,Teal.b,.35f);
        bdImg.raycastTarget=false;
        var fA=R("FillArea",sRT,Vector2.zero,Vector2.zero); FL(fA);
        fA.offsetMin=new Vector2(4,0); fA.offsetMax=new Vector2(-4,0);
        var fR=R("Fill",fA,Vector2.zero,Vector2.zero); FL(fR);
        var fillImg=fR.gameObject.AddComponent<Image>(); fillImg.color=Teal;
        fillImg.raycastTarget=false;
        var hA=R("HandleArea",sRT,Vector2.zero,Vector2.zero); FL(hA);
        var hR=R("Handle",hA,Vector2.zero,new Vector2(18,0)); AC(hR); hR.sizeDelta=new Vector2(18,26);
        var handleImg=hR.gameObject.AddComponent<Image>(); handleImg.color=Ice;
        // handleImg keeps raycastTarget=true (default) so the slider can be dragged
        _volSlider=sGO.AddComponent<Slider>();
        _volSlider.fillRect=fR; _volSlider.handleRect=hR; _volSlider.targetGraphic=handleImg;
        _volSlider.direction=Slider.Direction.LeftToRight; _volSlider.minValue=0; _volSlider.maxValue=1;
        _volSlider.value=musicVolume;
        // Store % label so runtime can wire it
        _volValueText = vvt;

        // Back btn
        RectTransform bRT=OBtn(cRT,"BACK",Teal,220,54,out _,out _,out _);
        bRT.anchoredPosition=new Vector2(0,-100);
        bRT.GetComponent<Button>().onClick.AddListener(()=>{ if(_inSettings) StartCoroutine(ToggleSettings(false)); });
    }

    void EnsureEventSystem()
    { if(FindObjectOfType<UnityEngine.EventSystems.EventSystem>())return;
      var es=new GameObject("EventSystem");
      es.AddComponent<UnityEngine.EventSystems.EventSystem>();
      es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();}

    // ══════════════════════════════════════════════════════════
    //  RUNTIME
    // ══════════════════════════════════════════════════════════
    void Start()
    {
        if(!_canvas){Debug.LogWarning("[CosmicMenu] Not built.");return;}
        _cam=Camera.main;
        if(!_cam){_cam=FindObjectOfType<Camera>();}
        if(_cam) _cam.orthographicSize=Screen.height/2f;
        _hoverT=new float[_btnRects!=null?_btnRects.Length:0];

        // Init floating star sprites & velocities
        InitStars();

        // Wire camera AND stars into star-line renderer
        if(_starlineGfx != null && _cam != null) 
        { 
            _starlineGfx.cam   = _cam;
            _starlineGfx.stars = _starDots;
            _starlineGfx.connectDist = connectDist;
            _starlineGfx.cursorReach = cursorReach;
            _starlineGfx.SetVerticesDirty(); 
        }
        else if(_starlineGfx == null)
            Debug.LogWarning("[CosmicMenu] StarlineGraphic missing — rebuild menu.");
        else if(_cam == null)
            Debug.LogWarning("[CosmicMenu] Camera.main not found — constellation disabled.");

        // Wire button listeners here (NOT in Build, because delegates don't serialize)
        WireButtonListeners();

        SetupAudio();
        StartCoroutine(Entrance());
        StartCoroutine(TitleShimmer());
        if(showShootingStars&&_shooters!=null&&_shooters.Length>0)
            StartCoroutine(ShootLoop());
    }

    void InitStars()
    {
        if(_starDots==null)return;
        _starVelocities=new Vector3[_starDots.Length];
        _starTwinkle   =new float[_starDots.Length];

        var sprite=CircSpr(16);
        var mat=AMat(Color.white);

        for(int i=0;i<_starDots.Length;i++)
        {
            if(!_starDots[i])continue;
            float spd=Random.Range(10f,26f);
            float ang=Random.Range(0f,360f)*Mathf.Deg2Rad;
            _starVelocities[i]=new Vector3(Mathf.Cos(ang)*spd,Mathf.Sin(ang)*spd,0);
            _starTwinkle[i]=Random.Range(0f,Mathf.PI*2f);

            if (!_starDots[i].TryGetComponent<SpriteRenderer>(out var sr))
                sr = _starDots[i].gameObject.AddComponent<SpriteRenderer>();
            sr.sprite=sprite; sr.material=mat; sr.sortingOrder=3;
            float sz=Random.Range(2.2f,5f);
            _starDots[i].localScale=Vector3.one*sz;
            float bri=Random.Range(.55f,1f);
            sr.color=new Color(bri,bri*.94f,1f,bri*.88f);
        }
    }

    void Update()
    {
        if(!_canvas)return;
        DriftStars();
        if(_ready) HoverUpdate();
    }

    void DriftStars()
    {
        if(_starDots==null||_starVelocities==null||!_cam)return;
        float hw=_cam.orthographicSize*_cam.aspect+60f;
        float hh=_cam.orthographicSize+60f;
        float dt=Time.deltaTime;

        for(int i=0;i<_starDots.Length;i++)
        {
            if(!_starDots[i])continue;
            var p=_starDots[i].position+_starVelocities[i]*dt;
            // Twinkling scale
            _starTwinkle[i]+=dt*(1.2f+i*.07f%1.5f);
            float sc=_starDots[i].localScale.x*(0.92f+0.08f*Mathf.Sin(_starTwinkle[i]));
            // Screen-wrap
            if(p.x>hw)p.x=-hw+1; else if(p.x<-hw)p.x=hw-1;
            if(p.y>hh)p.y=-hh+1; else if(p.y<-hh)p.y=hh-1;
            _starDots[i].position=p;
            _starDots[i].localScale=Vector3.one*sc;
        }
    }

    void SetupAudio()
    {
      if(_volSlider)
      { _volSlider.onValueChanged.RemoveAllListeners();
        _volSlider.onValueChanged.AddListener(v=>{
            musicVolume=v;
            if(_audioSource) _audioSource.volume=v;
            if(_volValueText) _volValueText.text=Mathf.RoundToInt(v*100)+"%";
        });
        if(_volValueText) _volValueText.text=Mathf.RoundToInt(musicVolume*100)+"%";
      }
      
      if(!bgMusic) return; // audio optional — slider still works
      if (!gameObject.TryGetComponent<AudioSource>(out _audioSource))
          _audioSource = gameObject.AddComponent<AudioSource>();
      _audioSource.clip=bgMusic; _audioSource.loop=true; _audioSource.spatialBlend=0;
      _audioSource.volume=musicVolume; _audioSource.Play();
    }

    // Wire all button onClick listeners at runtime (delegates don't serialize)
    void WireButtonListeners()
    {
        // Pre-add CanvasGroups so ToggleSettings can access them safely
        if(_titleRects!=null)
            foreach(var tr in _titleRects)
                if(tr && !tr.GetComponent<CanvasGroup>()) tr.gameObject.AddComponent<CanvasGroup>();
        if(_btnRects!=null)
            foreach(var br in _btnRects)
                if(br && !br.GetComponent<CanvasGroup>()) br.gameObject.AddComponent<CanvasGroup>();

        if(_btnRects==null) return;
        for(int i=0;i<_btnRects.Length;i++)
        { if(!_btnRects[i]) continue;
          var btn=_btnRects[i].GetComponent<Button>();
          if(!btn) continue;
          btn.onClick.RemoveAllListeners();
          int cap=i; var rt=_btnRects[i];
          btn.onClick.AddListener(()=>{
              if(!_ready || _inSettings) return;
              _ready=false;
              switch(cap){
                  case 0: StartCoroutine(EasyModeAnim(rt)); break;   // PLAY (default — story/easy mode)
                  case 1: StartCoroutine(PlayAnim(rt)); break;       // HardMode (opt-in hardcore)
                  case 2: StartCoroutine(ToggleSettings(true)); break;
                  case 3: StartCoroutine(QuitAnim(rt)); break;
              }});}
        
        // Back button inside settings panel
        if(_settingsPanel!=null)
        { var backBtn=_settingsPanel.GetComponentInChildren<Button>();
          if(backBtn!=null)
          { backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(()=>{ if(_inSettings) StartCoroutine(ToggleSettings(false)); });
          }}
    }

    IEnumerator Entrance()
    { _masterCG.alpha=0; _masterCG.blocksRaycasts=false;
      float t=0; while(t<1.5f){t+=Time.deltaTime;_masterCG.alpha=Mathf.SmoothStep(0,1,t/1.5f);yield return null;}
      _masterCG.alpha=1;
      if(_titleRects!=null)foreach(var tr in _titleRects){if(!tr)continue;StartCoroutine(Punch(tr,1.10f,.20f));yield return new WaitForSeconds(.14f);}
      yield return new WaitForSeconds(.10f);
      if(_btnRects!=null)foreach(var br in _btnRects){if(!br)continue;StartCoroutine(SlideUp(br,60f,.30f));yield return new WaitForSeconds(.10f);}
      yield return new WaitForSeconds(.38f);_ready=true; _masterCG.blocksRaycasts=true;}

    IEnumerator Punch(Transform t,float pk,float d)
    { if(!t)yield break;
      float e=0;while(e<d){e+=Time.deltaTime;t.localScale=Vector3.Lerp(Vector3.one,Vector3.one*pk,e/d);yield return null;}
      e=0;while(e<d){e+=Time.deltaTime;t.localScale=Vector3.Lerp(Vector3.one*pk,Vector3.one,e/d);yield return null;}
      t.localScale=Vector3.one;}

    IEnumerator SlideUp(RectTransform rt,float dist,float dur)
    { if(!rt)yield break;
      var tgt=rt.anchoredPosition;rt.anchoredPosition=tgt-new Vector2(0,dist);
      float e=0;while(e<dur){e+=Time.deltaTime;float p=Mathf.SmoothStep(0,1,e/dur);
      rt.anchoredPosition=Vector2.Lerp(tgt-new Vector2(0,dist),tgt,p);yield return null;}
      rt.anchoredPosition=tgt;}

    IEnumerator TitleShimmer()
    { while(true){yield return new WaitForSeconds(4.2f);
      if(_titleTexts==null||_titleTexts.Length<2)continue;
      var shimmerText = _titleTexts[1];
      if(!shimmerText) continue;
      float d=.88f,t2=0;
      while(t2<d){
        if(!shimmerText) break;
        t2+=Time.deltaTime;
        shimmerText.color=Color.Lerp(Gold,new Color(1,1,.88f),Mathf.Sin(t2/d*Mathf.PI)*.62f);
        yield return null;
      }
      if(shimmerText) shimmerText.color=Gold;}}

    IEnumerator ShootLoop()
    { while(true){yield return new WaitForSeconds(Random.Range(3f,7f));
      if(_shooters!=null&&_shooters.Length>0)
          StartCoroutine(FireStar(_shooters[Random.Range(0,_shooters.Length)]));}}

    IEnumerator FireStar(LineRenderer lr)
    { if(!lr)yield break;
      float hw=Screen.width*.5f,hh=Screen.height*.5f;
      var st=new Vector3(Random.Range(-hw*.2f,hw*.8f),Random.Range(hh*.1f,hh*.9f),1);
      var dr=new Vector3(Random.Range(-1.3f,-.2f),Random.Range(-.8f,-.1f),0).normalized;
      float spd=Random.Range(Screen.width*1.6f,Screen.width*2.5f);
      float len=Random.Range(80f,220f),dur=Random.Range(.22f,.52f);
      Color sc=Random.value>.5f?Color.white:Gold;
      lr.enabled=true;float t=0;
      while(t<dur){t+=Time.deltaTime;float p=t/dur;
        var tip=st+dr*spd*t;
        lr.SetPosition(0,tip-dr*len*(1-p*.5f));lr.SetPosition(1,tip);
        float a=Mathf.Sin(p*Mathf.PI);
        lr.startColor=new Color(sc.r,sc.g,sc.b,0);lr.endColor=new Color(sc.r,sc.g,sc.b,a);
        yield return null;}
      lr.enabled=false;}

    // ── Interactive Buttons Animations ────────────────────────
    IEnumerator PlayAnim(RectTransform rt)
    {
      PlayerProgress.storyMode = false;
      if(_audioSource) { var sw=gameObject.AddComponent<AudioSource>(); sw.clip=_audioSource.clip; sw.PlayOneShot(sw.clip); } // stub sound
      float e=0, d=.6f;
      Vector3 sTgt=new Vector3(1.3f,1.3f,1);
      while(e<d){e+=Time.deltaTime;float p=e/d;
        rt.localScale=Vector3.Lerp(Vector3.one*1.05f,sTgt,p*p);
        _masterCG.alpha=1-p;
        yield return null;}
      SceneManager.LoadScene(playSceneName);
    }

    IEnumerator EasyModeAnim(RectTransform rt)
    {
      PlayerProgress.storyMode = true;
      if(_audioSource) { var sw=gameObject.AddComponent<AudioSource>(); sw.clip=_audioSource.clip; sw.PlayOneShot(sw.clip); } // stub sound
      float e=0, d=.6f;
      Vector3 sTgt=new Vector3(1.3f,1.3f,1);
      while(e<d){e+=Time.deltaTime;float p=e/d;
        rt.localScale=Vector3.Lerp(Vector3.one*1.05f,sTgt,p*p);
        _masterCG.alpha=1-p;
        yield return null;}
      SceneManager.LoadScene(playSceneName);
    }

    IEnumerator QuitAnim(RectTransform rt)
    { 
      float e=0, d=.5f;
      while(e<d){e+=Time.deltaTime;float p=e/d;
        rt.localScale=Vector3.Lerp(Vector3.one*1.05f,Vector3.zero,p*p);
        _masterCG.alpha=1-(p*.5f);
        yield return null;}
      _masterCG.alpha=0;
      Application.Quit();
#if UNITY_EDITOR
      UnityEditor.EditorApplication.isPlaying=false;
#endif
    }

    IEnumerator ToggleSettings(bool open)
    {
        _ready=false; _inSettings=open;
        var cg = _settingsPanel.GetComponent<CanvasGroup>();
        if(open){ cg.blocksRaycasts=true; cg.interactable=true;}
        else { cg.blocksRaycasts=false; cg.interactable=false;}
        
        float e=0, d=.45f;
        var sSz = new Vector2(510,67); var eSz = new Vector2(560,360);
        var sPos = new Vector2(0,-178); var ePos = Vector2.zero;
        
        var bg = _settingsPanel.GetComponent<Image>();
        if(!bg) bg=_settingsPanel.gameObject.AddComponent<Image>();
        bg.type=Image.Type.Simple;

        while(e<d){e+=Time.deltaTime; float p=Mathf.SmoothStep(0,1,e/d);
            float f = open ? 1-p : p;
            if(_titleRects!=null && _titleRects.Length>0 && _titleRects[0]) _titleRects[0].GetComponent<CanvasGroup>().alpha = f;
            if(_titleRects!=null && _titleRects.Length>1 && _titleRects[1]) _titleRects[1].GetComponent<CanvasGroup>().alpha = f;
            if(_btnRects!=null){
                // Fade out Play (0), Easy Mode (1), and Quit (3); the Settings button (2)
                // is the one "selected" to open the panel, so it inverts its alpha.
                if(_btnRects.Length>0 && _btnRects[0]) _btnRects[0].GetComponent<CanvasGroup>().alpha = f;
                if(_btnRects.Length>1 && _btnRects[1]) _btnRects[1].GetComponent<CanvasGroup>().alpha = f;
                if(_btnRects.Length>3 && _btnRects[3]) _btnRects[3].GetComponent<CanvasGroup>().alpha = f;
                if(_btnRects.Length>2 && _btnRects[2]) _btnRects[2].GetComponent<CanvasGroup>().alpha = open ? 1-p : p;
            }
            cg.alpha = open ? p : 1-p;
            _settingsPanel.sizeDelta = Vector2.Lerp(open ? sSz : eSz, open ? eSz : sSz, p);
            _settingsPanel.anchoredPosition = Vector2.Lerp(open ? sPos : ePos, open ? ePos : sPos, p);
            bg.color = Color.Lerp(open ? BtnBg : new Color(0.04f,0.08f,0.18f,.97f), open ? new Color(0.04f,0.08f,0.18f,.97f) : BtnBg, p);
            yield return null;
        }
        if(!open) _ready=true;
    }

    IEnumerator FadeGo(string scene)
    { _ready=false;float t=0;
      while(t<.5f){t+=Time.deltaTime;_masterCG.alpha=1-t/.5f;yield return null;}
      SceneManager.LoadScene(scene);}

    void HoverUpdate()
    {
      if(_inSettings) return; // disable hover when in settings
      if(_btnRects==null) return;
      // Grow _hoverT if _btnRects was extended in the inspector after Build
      if(_hoverT==null || _hoverT.Length<_btnRects.Length) _hoverT=new float[_btnRects.Length];
      Vector2 mouse=Input.mousePosition;
      for(int i=0;i<_btnRects.Length;i++)
      { if(!_btnRects[i])continue;
        bool hit=RectTransformUtility.RectangleContainsScreenPoint(_btnRects[i],mouse,null);
        _hoverT[i]=Mathf.MoveTowards(_hoverT[i],hit?1f:0f,Time.deltaTime*7f);
        float h=_hoverT[i];
        _btnRects[i].localScale=Vector3.Lerp(Vector3.one,new Vector3(1.05f,1.05f,1),h);
        if(_btnBorders!=null && i<_btnBorders.Length && _btnBorders[i] && _btnAccents!=null && i<_btnAccents.Length)
        { var a=_btnAccents[i];
          _btnBorders[i].color=Color.Lerp(new Color(a.r,a.g,a.b,.38f),new Color(a.r,a.g,a.b,1f),h);}
        if(_btnBgs!=null && i<_btnBgs.Length && _btnBgs[i]) _btnBgs[i].color=Color.Lerp(BtnBg,BtnHov,h);
        if(_btnLabels!=null && i<_btnLabels.Length && _btnLabels[i]) _btnLabels[i].color=Color.Lerp(new Color(.80f,.80f,.85f,1),Color.white,h);}}

    // ── Helpers ───────────────────────────────────────────────
    static GameObject Go(string n,Transform p){var g=new GameObject(n);g.transform.SetParent(p,false);return g;}
    static RectTransform R(string n,Transform p,Vector2 pos,Vector2 sz)
    { var g=new GameObject(n);var r=g.AddComponent<RectTransform>();r.SetParent(p,false);
      AC(r);r.anchoredPosition=pos;r.sizeDelta=sz;return r;}
    static void AC(RectTransform r){r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);}
    static void FL(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.sizeDelta=Vector2.zero;r.anchoredPosition=Vector2.zero;}

    Sprite CircSpr(int res)
    { var tex=new Texture2D(res,res,TextureFormat.RGBA32,false);tex.filterMode=FilterMode.Bilinear;
      float h2=res/2f;
      for(int y=0;y<res;y++)for(int x=0;x<res;x++)
      { float d=Vector2.Distance(new Vector2(x,y),new Vector2(h2,h2));
        tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(1-Mathf.InverseLerp(h2*.50f,h2,d))));}
      tex.Apply();return Sprite.Create(tex,new Rect(0,0,res,res),Vector2.one*.5f);}

    Material AMat(Color col)
    { var mat=new Material(Shader.Find("Particles/Standard Unlit")
        ??Shader.Find("Particles/Additive")
        ??Shader.Find("Legacy Shaders/Particles/Additive")
        ??Shader.Find("Sprites/Default"));
      mat.color=col;
      if(mat.HasProperty("_SrcBlend"))mat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
      if(mat.HasProperty("_DstBlend"))mat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.One);
      if(mat.HasProperty("_ZWrite"))  mat.SetFloat("_ZWrite",0);
      return mat;}
}
