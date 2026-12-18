using System.Collections.Generic;
using UnityEngine;

public static class DeadzoneBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void StartGame()
    {
        if (Object.FindObjectOfType<DeadzoneGame>() != null) return;
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        QualitySettings.vSyncCount = 0;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.fogColor = new Color(0.055f, 0.075f, 0.09f);
        RenderSettings.ambientLight = new Color(0.28f, 0.30f, 0.33f);

        GameObject root = new GameObject("DEADZONE_Runtime");
        root.AddComponent<DeadzoneGame>();
    }
}

public class DeadzoneGame : MonoBehaviour
{
    public static DeadzoneGame I;
    public PlayerMotor player;
    public int wave = 1, score = 0, kills = 0;
    public int alive = 0;
    public bool gameOver = false;
    private float nextWaveAt = -1f;
    private readonly List<ZombieAI> zombies = new List<ZombieAI>();
    private Material groundMat, wallMat, metalMat, zombieMat, skinMat, glowMat;

    void Awake()
    {
        I = this;
        groundMat = Mat(new Color(0.105f,0.13f,0.14f));
        wallMat = Mat(new Color(0.19f,0.22f,0.23f));
        metalMat = Mat(new Color(0.075f,0.09f,0.105f), 0.65f);
        zombieMat = Mat(new Color(0.24f,0.34f,0.25f));
        skinMat = Mat(new Color(0.42f,0.46f,0.35f));
        glowMat = Mat(new Color(0.15f,0.95f,0.72f), 0.25f, true);
        BuildArena();
        BuildPlayer();
        BuildLighting();
        SpawnWave();
    }

    Material Mat(Color c, float metallic = 0f, bool emissive = false)
    {
        Material m = new Material(Shader.Find("Standard"));
        m.color = c; m.SetFloat("_Metallic", metallic); m.SetFloat("_Glossiness", 0.35f);
        if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 1.6f); }
        return m;
    }

    GameObject Cube(string n, Vector3 p, Vector3 s, Material m)
    {
        GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name=n; o.transform.position=p; o.transform.localScale=s;
        o.GetComponent<Renderer>().material=m; return o;
    }

    void BuildArena()
    {
        Cube("Concrete arena floor",new Vector3(0,-0.35f,0),new Vector3(54,0.6f,54),groundMat);
        // Industrial perimeter and cover blocks
        for(int i=-2;i<=2;i++)
        {
            Cube("Perimeter wall",new Vector3(i*10,2.1f,26),new Vector3(9.8f,4.2f,0.8f),wallMat);
            Cube("Perimeter wall",new Vector3(i*10,2.1f,-26),new Vector3(9.8f,4.2f,0.8f),wallMat);
            Cube("Perimeter wall",new Vector3(26,2.1f,i*10),new Vector3(0.8f,4.2f,9.8f),wallMat);
            Cube("Perimeter wall",new Vector3(-26,2.1f,i*10),new Vector3(0.8f,4.2f,9.8f),wallMat);
        }
        for(int i=0;i<10;i++)
        {
            float a=i*2.399f, r=9f+(i%3)*3f;
            Vector3 p=new Vector3(Mathf.Cos(a)*r,0.8f,Mathf.Sin(a)*r);
            GameObject c=Cube("Concrete cover",p,new Vector3(2.8f,1.6f,2.8f),i%2==0?wallMat:metalMat);
            c.transform.rotation=Quaternion.Euler(0,i*27,0);
        }
        for(int i=0;i<6;i++)
        {
            Vector3 p=new Vector3(-18+i*7.2f,0.12f,Random.Range(-19f,19f));
            GameObject crate=Cube("Supply crate",p+Vector3.up*0.9f,new Vector3(1.8f,1.8f,1.8f),metalMat);
            crate.transform.rotation=Quaternion.Euler(0,Random.Range(0,360),0);
            Cube("Crate status light",crate.transform.position+new Vector3(0,0.92f,0),new Vector3(0.65f,0.05f,0.65f),glowMat);
        }
    }

    void BuildLighting()
    {
        GameObject sun=new GameObject("Cold moonlight");
        Light l=sun.AddComponent<Light>(); l.type=LightType.Directional;
        l.color=new Color(0.58f,0.7f,0.86f); l.intensity=0.85f;
        sun.transform.rotation=Quaternion.Euler(48,-32,0);
        GameObject fill=new GameObject("Green industrial glow");
        Light f=fill.AddComponent<Light>(); f.type=LightType.Point; f.color=new Color(0.12f,0.75f,0.58f);
        f.intensity=5f; f.range=24f; fill.transform.position=new Vector3(0,5,0);
    }

    void BuildPlayer()
    {
        GameObject p=new GameObject("Survivor");
        p.transform.position=new Vector3(0,0.2f,-17);
        CharacterController cc=p.AddComponent<CharacterController>();
        cc.height=1.8f; cc.radius=0.34f; cc.center=new Vector3(0,0.9f,0);
        player=p.AddComponent<PlayerMotor>();
        player.controller=cc;
        GameObject cam=new GameObject("First Person Camera");
        cam.transform.SetParent(p.transform); cam.transform.localPosition=new Vector3(0,1.55f,0);
        player.cam=cam.AddComponent<Camera>(); player.cam.fieldOfView=78;
        player.cam.nearClipPlane=0.04f;
        cam.AddComponent<AudioListener>();
        BuildViewmodel(cam.transform);
    }

    void BuildViewmodel(Transform parent)
    {
        GameObject rig=new GameObject("Procedural FPS Arms and Weapon");
        rig.transform.SetParent(parent); rig.transform.localPosition=new Vector3(0.28f,-0.28f,0.62f);
        rig.transform.localRotation=Quaternion.identity;
        player.viewmodel=rig.transform;
        Material sleeve=Mat(new Color(0.12f,0.16f,0.18f));
        Material glove=Mat(new Color(0.28f,0.31f,0.29f));
        player.weaponBody=Cube("Rifle receiver",rig.transform.position,new Vector3(0.18f,0.17f,0.56f),metalMat).transform;
        player.weaponBody.SetParent(rig.transform,false); player.weaponBody.localPosition=new Vector3(0,0,0.16f);
        CubeChild(rig.transform,"Barrel",new Vector3(0,0.015f,0.53f),new Vector3(0.07f,0.07f,0.45f),metalMat);
        CubeChild(rig.transform,"Top rail",new Vector3(0,0.105f,0.12f),new Vector3(0.08f,0.035f,0.28f),glowMat);
        CubeChild(rig.transform,"Right forearm",new Vector3(0.19f,-0.12f,0.18f),new Vector3(0.15f,0.16f,0.48f),sleeve);
        CubeChild(rig.transform,"Right glove",new Vector3(0.12f,-0.06f,0.38f),new Vector3(0.13f,0.12f,0.18f),glove);
        CubeChild(rig.transform,"Left forearm",new Vector3(-0.17f,-0.16f,0.3f),new Vector3(0.14f,0.15f,0.38f),sleeve);
        CubeChild(rig.transform,"Left glove",new Vector3(-0.11f,-0.08f,0.39f),new Vector3(0.14f,0.11f,0.16f),glove);
        player.SetWeapon(0);
    }

    void CubeChild(Transform parent,string n,Vector3 p,Vector3 s,Material m)
    {
        GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name=n; o.transform.SetParent(parent,false);
        o.transform.localPosition=p; o.transform.localScale=s; o.GetComponent<Renderer>().material=m;
        Collider c=o.GetComponent<Collider>(); if(c) Destroy(c);
    }

    public void SpawnWave()
    {
        int count=5+(wave-1)*2;
        for(int i=0;i<count;i++)
        {
            float a=(i/(float)count)*Mathf.PI*2f+Random.Range(-0.3f,0.3f);
            Vector3 pos=new Vector3(Mathf.Cos(a)*Random.Range(18f,22f),0,Mathf.Sin(a)*Random.Range(18f,22f));
            GameObject z=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            z.name="Infected"; z.transform.position=pos+Vector3.up*0.9f;
            z.transform.localScale=new Vector3(0.75f,0.95f,0.75f);
            z.GetComponent<Renderer>().material=zombieMat;
            CapsuleCollider col=z.GetComponent<CapsuleCollider>(); col.height=1.9f; col.radius=0.38f;
            ZombieAI ai=z.AddComponent<ZombieAI>(); ai.Setup(skinMat,metalMat);
            zombies.Add(ai);
        }
        alive=count;
    }

    public void ZombieKilled(ZombieAI z)
    {
        if(zombies.Remove(z)){kills++; score+=100; alive=Mathf.Max(0,alive-1);}
        if(alive==0 && nextWaveAt<0) nextWaveAt=Time.time+4f;
    }

    void Update()
    {
        if(nextWaveAt>0 && Time.time>=nextWaveAt)
        { nextWaveAt=-1; wave++; if(player) player.health=Mathf.Min(100,player.health+20); SpawnWave(); }
    }

    void OnGUI()
    {
        GUI.skin.label.fontSize=Mathf.Max(16,Screen.height/38);
        GUI.skin.button.fontSize=Mathf.Max(15,Screen.height/42);
        GUI.color=new Color(0.82f,0.96f,0.93f);
        GUI.Label(new Rect(22,14,260,42),"DEADZONE  //  SURVIVAL");
        GUI.Label(new Rect(22,52,240,34),"WAVE  "+wave+"     INFECTED  "+alive);
        GUI.Label(new Rect(22,Screen.height-58,240,42),"HP  "+(player?Mathf.CeilToInt(player.health):0)+"     KILLS  "+kills);
        GUI.Label(new Rect(Screen.width-230,18,210,38),player?player.WeaponName+"  "+player.ammo+"/"+player.reserve:"");
        GUI.color=Color.white;
        float bw=Screen.width*0.105f, bh=Screen.height*0.105f;
        if(GUI.Button(new Rect(Screen.width-bw-24,Screen.height-bh-24,bw,bh),"FIRE")) player.Fire();
        if(GUI.Button(new Rect(Screen.width-bw*2-36,Screen.height-bh*0.75f-24,bw*0.85f,bh*0.75f),"AIM")) player.aiming=!player.aiming;
        if(GUI.Button(new Rect(Screen.width-bw*2-36,Screen.height-bh*1.65f-32,bw*0.85f,bh*0.75f),"RELOAD")) player.Reload();
        if(GUI.Button(new Rect(Screen.width-bw*3-45,Screen.height-bh-24,bw*0.85f,bh),"SWAP")) player.NextWeapon();
        if(GUI.Button(new Rect(24,Screen.height-bh-25,bw*1.05f,bh),"SPRINT")) player.sprinting=true; else player.sprinting=false;
        if(gameOver)
        {
            GUI.color=new Color(0,0,0,0.8f); GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color=Color.white; GUI.skin.label.fontSize=Screen.height/12;
            GUI.Label(new Rect(0,Screen.height*0.35f,Screen.width,90),"YOU WERE OVERRUN",new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter});
            GUI.skin.label.fontSize=Screen.height/28;
            GUI.Label(new Rect(0,Screen.height*0.49f,Screen.width,50),"SURVIVED TO WAVE "+wave+"   •   KILLS "+kills,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter});
            if(GUI.Button(new Rect(Screen.width*0.4f,Screen.height*0.62f,Screen.width*0.2f,60),"RESTART")) UnityEngine.SceneManagement.SceneManager.LoadScene(0);
        }
    }
}

public class PlayerMotor : MonoBehaviour
{
    public CharacterController controller;
    public Camera cam;
    public Transform viewmodel, weaponBody;
    public float health=100;
    public int ammo=30, reserve=180, weapon=0;
    public bool aiming=false, sprinting=false;
    public string WeaponName { get { return new[]{"ASSAULT RIFLE","BREACH SHOTGUN","PULSE RIFLE","ROCKET LAUNCHER"}[weapon]; } }
    private float pitch, shotTimer, reloadTimer, bob, recoil;
    private Vector2 lookDelta;
    private Vector2 moveStick;
    private Vector2 leftStart;
    private int leftFinger=-1,rightFinger=-1;
    private bool fireHeld;
    private readonly int[] mags={30,8,40,4};
    private readonly int[] reserves={180,48,240,20};
    private readonly int[] savedAmmo={30,8,40,4};
    private readonly int[] savedReserve={180,48,240,20};
    private bool weaponReady=false;
    private readonly float[] delays={0.105f,0.65f,0.075f,0.9f};

    void Update()
    {
        if(DeadzoneGame.I.gameOver) return;
        shotTimer-=Time.deltaTime;
        if(reloadTimer>0)
        {
            reloadTimer-=Time.deltaTime;
            if(reloadTimer<=0)
            {
                int need=mags[weapon]-ammo;
                int take=Mathf.Min(need,reserve);
                ammo+=take; reserve-=take;
                savedAmmo[weapon]=ammo; savedReserve[weapon]=reserve;
            }
        }
        float mx=Input.GetAxisRaw("Horizontal"), mz=Input.GetAxisRaw("Vertical");
        Vector2 touchMove=Vector2.zero; lookDelta=Vector2.zero;
        for(int i=0;i<Input.touchCount;i++)
        {
            Touch t=Input.GetTouch(i);
            if(t.phase==TouchPhase.Began)
            {
                if(t.position.x<Screen.width*0.45f && t.position.y<Screen.height*0.72f){leftFinger=t.fingerId;leftStart=t.position;}
                else if(t.position.x>Screen.width*0.42f && t.position.y<Screen.height*0.72f){rightFinger=t.fingerId;}
            }
            if(t.fingerId==leftFinger)
            {
                Vector2 d=(t.position-leftStart)/(Screen.height*0.14f); touchMove=Vector2.ClampMagnitude(d,1);
                if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled) leftFinger=-1;
            }
            if(t.fingerId==rightFinger)
            {
                if(t.phase==TouchPhase.Moved) lookDelta+=t.deltaPosition;
                if(t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled) rightFinger=-1;
            }
        }
        if(leftFinger!=-1){mx=touchMove.x;mz=touchMove.y;}
        if(Input.GetMouseButton(1)) lookDelta+=new Vector2(Input.GetAxis("Mouse X")*12,Input.GetAxis("Mouse Y")*12);
        float sens=aiming?0.075f:0.12f;
        transform.Rotate(Vector3.up,lookDelta.x*sens);
        pitch=Mathf.Clamp(pitch-lookDelta.y*sens,-78,78);
        cam.transform.localRotation=Quaternion.Euler(pitch,0,0);
        cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,aiming?54f:78f,Time.deltaTime*10f);
        float speed=sprinting?7.3f:4.4f;
        Vector3 move=(transform.right*mx+transform.forward*mz);
        if(move.sqrMagnitude>1)move.Normalize();
        if(controller.isGrounded && Input.GetKeyDown(KeyCode.Space)) vertical=5.5f;
        vertical-=19f*Time.deltaTime;
        controller.Move((move*speed+Vector3.up*vertical)*Time.deltaTime);
        if(Input.GetKeyDown(KeyCode.R))Reload();
        if(Input.GetKeyDown(KeyCode.Q))NextWeapon();
        if(Input.GetMouseButton(0)||Input.GetKey(KeyCode.F))Fire();
        bob+=Time.deltaTime*(move.magnitude>0.1f?11f:2f);
        recoil=Mathf.Lerp(recoil,0,Time.deltaTime*8f);
        if(viewmodel)
        {
            Vector3 basePos=new Vector3(0.28f,-0.28f,0.62f);
            float reloadDip=reloadTimer>0?0.18f:0f;
            viewmodel.localPosition=basePos+new Vector3(Mathf.Sin(bob)*0.012f,-Mathf.Abs(Mathf.Cos(bob))*0.012f-reloadDip,-recoil*0.12f);
            viewmodel.localRotation=Quaternion.Euler(recoil*5f+(reloadTimer>0?28f:0f),0,Mathf.Sin(bob)*1.2f+(reloadTimer>0?12f:0f));
        }
        if(Input.GetKeyDown(KeyCode.Alpha1))SetWeapon(0);
        if(Input.GetKeyDown(KeyCode.Alpha2))SetWeapon(1);
        if(Input.GetKeyDown(KeyCode.Alpha3))SetWeapon(2);
        if(Input.GetKeyDown(KeyCode.Alpha4))SetWeapon(3);
    }
    private float vertical;
    public void Fire()
    {
        if(shotTimer>0||reloadTimer>0||ammo<=0||DeadzoneGame.I.gameOver)return;
        shotTimer=delays[weapon];ammo--;recoil=1f;
        float spread=weapon==1?0.055f:weapon==2?0.008f:0.018f;
        int pellets=weapon==1?8:1;
        for(int i=0;i<pellets;i++)
        {
            Vector3 dir=cam.transform.forward+cam.transform.right*Random.Range(-spread,spread)+cam.transform.up*Random.Range(-spread,spread);
            if(Physics.Raycast(cam.transform.position,dir,out RaycastHit hit,weapon==3?65:90))
            {
                ZombieAI z=hit.collider.GetComponent<ZombieAI>();
                if(z)z.Damage(weapon==1?18:weapon==3?100:weapon==2?24:34);
                if(weapon==3)
                {
                    Collider[] near=Physics.OverlapSphere(hit.point,5f);
                    foreach(Collider c in near){ZombieAI other=c.GetComponent<ZombieAI>();if(other)other.Damage(75);}
                }
            }
        }
    }
    public void Reload()
    { if(reloadTimer<=0&&ammo<mags[weapon]&&reserve>0)reloadTimer=weapon==3?1.8f:weapon==1?1.55f:1.35f; }
    public void NextWeapon(){SetWeapon((weapon+1)%4);}
    public void SetWeapon(int index)
    {
        weapon=index;ammo=mags[weapon];reserve=reserves[weapon];reloadTimer=0;
        if(weaponBody)
        {
            weaponBody.localScale=weapon==1?new Vector3(.23f,.18f,.42f):weapon==2?new Vector3(.2f,.2f,.62f):weapon==3?new Vector3(.3f,.27f,.38f):new Vector3(.18f,.17f,.56f);
            weaponBody.localPosition=weapon==3?new Vector3(0,0,0.12f):new Vector3(0,0,0.16f);
        }
    }
    public void Damage(float d){health-=d;if(health<=0){health=0;DeadzoneGame.I.gameOver=true;}}
}

public class ZombieAI : MonoBehaviour
{
    private float hp=100,attackTimer=0,anim=0;
    private Transform player;
    private Material skin,cloth;
    private Transform head,armL,armR,legL,legR;
    private bool dead=false;
    public void Setup(Material skinMat,Material clothes)
    {
        skin=skinMat;cloth=clothes;player=DeadzoneGame.I.player.transform;
        transform.position=new Vector3(transform.position.x,0.95f,transform.position.z);
        head=Part("Head",PrimitiveType.Sphere,new Vector3(0,0.72f,0),new Vector3(.42f,.45f,.4f),skin);
        armL=Part("Left arm",PrimitiveType.Capsule,new Vector3(-.48f,.2f,0),new Vector3(.2f,.53f,.2f),skin);
        armR=Part("Right arm",PrimitiveType.Capsule,new Vector3(.48f,.2f,0),new Vector3(.2f,.53f,.2f),skin);
        legL=Part("Left leg",PrimitiveType.Capsule,new Vector3(-.2f,-.48f,0),new Vector3(.24f,.55f,.24f),cloth);
        legR=Part("Right leg",PrimitiveType.Capsule,new Vector3(.2f,-.48f,0),new Vector3(.24f,.55f,.24f),cloth);
    }
    Transform Part(string n,PrimitiveType type,Vector3 pos,Vector3 scale,Material m)
    {
        GameObject o=GameObject.CreatePrimitive(type);o.name=n;o.transform.SetParent(transform,false);
        o.transform.localPosition=pos;o.transform.localScale=scale;o.GetComponent<Renderer>().material=m;
        Collider c=o.GetComponent<Collider>();if(c)Destroy(c);return o.transform;
    }
    void Update()
    {
        if(dead||!player||DeadzoneGame.I.gameOver)return;
        float d=Vector3.Distance(transform.position,player.position);
        Vector3 dir=(player.position-transform.position);dir.y=0;
        if(dir.sqrMagnitude>0.01f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*5f);
        if(d>1.65f)
        {
            float sp= d>11?2.2f:3.35f;
            transform.position+=transform.forward*sp*Time.deltaTime;
            anim+=Time.deltaTime*8f;
            legL.localRotation=Quaternion.Euler(Mathf.Sin(anim)*32,0,0);
            legR.localRotation=Quaternion.Euler(-Mathf.Sin(anim)*32,0,0);
            armL.localRotation=Quaternion.Euler(-Mathf.Sin(anim)*24,0,-10);
            armR.localRotation=Quaternion.Euler(Mathf.Sin(anim)*24,0,10);
        }
        else
        {
            attackTimer-=Time.deltaTime;
            armL.localRotation=Quaternion.Euler(-55+Mathf.Sin(Time.time*8)*8,0,-25);
            armR.localRotation=Quaternion.Euler(-55-Mathf.Sin(Time.time*8)*8,0,25);
            if(attackTimer<=0){attackTimer=1.05f;DeadzoneGame.I.player.Damage(9f);}
        }
    }
    public void Damage(float d)
    {
        if(dead)return;hp-=d;
        if(hp<=0)
        {
            dead=true;DeadzoneGame.I.ZombieKilled(this);
            transform.Rotate(0,0,90);transform.position+=Vector3.down*.45f;
            Destroy(gameObject,2.5f);
        }
        else transform.localScale*=0.985f;
    }
}
