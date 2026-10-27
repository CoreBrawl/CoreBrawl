using UnityEngine;

namespace CoreBrawl
{
    // Resolution-independent vector presentation. No external art or scene wiring required.
    public partial class CoreBrawlGame
    {
        static readonly Color Ink = new Color(.035f, .052f, .085f);
        static readonly Color Panel = new Color(.07f, .095f, .14f);
        static readonly Color Muted = new Color(.72f, .79f, .86f);
        static readonly Color Mint = new Color(.51f, 1f, .76f);
        static readonly Color[] JobColors = { new Color(1,.64f,.34f), new Color(.61f,.52f,1), new Color(.38f,.8f,1), new Color(1,.45f,.55f) };
        static readonly string[] Roles = { "THE VANGUARD", "THE PHANTOM", "THE CATALYST", "THE OUTLAW" };
        static readonly string[] Descriptions = { "Heavy blade. Heavier impact.\nWin the edge with raw knockback.", "Close the gap. Break their rhythm.\nFast strikes and a blink attack.", "Control space with arcane force.\nWide blasts and falling meteors.", "Keep your distance. Keep firing.\nRapid shots and missile rain." };
        static readonly string[] Specials = { "DASH SLASH", "SHADOW STEP", "ARCANE NOVA", "SCATTER SHOT" };
        GUIStyle textStyle;
        Texture2D disc;
        bool readOnlyPreview;

        void SetupGUI()
        {
            if (textStyle == null) textStyle = new GUIStyle(GUI.skin.label) { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), wordWrap = true };
            if (disc == null)
            {
                disc = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) disc.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((31 - Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f))) * 2)));
                disc.Apply();
            }
        }
        void Box(float x, float y, float w, float h, Color color) { GUI.color = color; GUI.DrawTexture(new Rect(x,y,w,h), Texture2D.whiteTexture); GUI.color = Color.white; }
        void Circle(float x, float y, float r, Color color) { GUI.color = color; GUI.DrawTexture(new Rect(x-r,y-r,r*2,r*2), disc); GUI.color = Color.white; }
        void Text(string text, float x, float y, float w, int size, Color color, bool bold = false, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            textStyle.fontSize = size; textStyle.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal; textStyle.normal.textColor = color; textStyle.alignment = anchor;
            GUI.Label(new Rect(x,y,w, 600), text, textStyle);
        }
        bool Button(string label, float x, float y, float w, float h, Color accent, bool filled = false)
        {
            var rect = new Rect(x,y,w,h); bool hover = rect.Contains(Event.current.mousePosition);
            Box(x,y,w,h, filled ? accent : hover ? new Color(.16f,.21f,.27f) : Panel);
            Box(x,y,w,2,accent);
            Text(label,x,y + (h-21)/2,w,16,filled ? Ink : Color.white,true,TextAnchor.UpperCenter);
            return !readOnlyPreview && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
        void Line(float x1, float y1, float x2, float y2, float width, Color c)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(x1,y1),new Vector2(x2,y2)) / Mathf.Max(1,width*.5f)));
            for (int i=0;i<=steps;i++) { float t=i/(float)steps; Box(Mathf.Lerp(x1,x2,t)-width/2,Mathf.Lerp(y1,y2,t)-width/2,width,width,c); }
        }
        void Diamond(float x, float y, float r, Color c)
        {
            float half = r * .7071f;
            for (float row=-half;row<half;row+=1) { float span=half-Mathf.Abs(row+.5f); if (span>0) Box(x-span,y+row,span*2,1,c); }
        }
        void OnGUI()
        {
            if ((gameObject.hideFlags & HideFlags.DontSave) != 0) return;
            DrawScreen(Screen.width, Screen.height);
        }
        void DrawScreen(float width, float height)
        {
            SetupGUI(); GUI.depth = -100;
            var previousMatrix = GUI.matrix;
            float scale = Mathf.Min(width / 1280f, height / 720f);
            GUI.matrix = previousMatrix * Matrix4x4.TRS(new Vector3((width-1280*scale)/2,(height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
            Box(0,0,1280,720,Ink);
            if (menu) MainMenu(); else if (State.phase == 0) LobbyUI(); else BattleUI();
            if (help) HelpUI();
            GUI.matrix = previousMatrix;
        }
#if UNITY_EDITOR
        public void DrawEditorPreview(int page, int map, float width, float height)
        {
            menu = page == 0; practice = true; connected = true;
            State.map = map; State.phase = page == 2 ? 2 : 0;
            State.players[0].x = -4; State.players[0].y = 1.15f;
            State.players[1].x = 4; State.players[1].y = 1.15f; State.players[1].job = 2;
            State.coreHP = 100;
            readOnlyPreview = true;
            DrawScreen(width,height);
            readOnlyPreview = false;
        }
#endif
        void GridBackground()
        {
            for (int x = 0; x < 1280; x += 40) Box(x,0,1,720,new Color(.09f,.12f,.16f));
            for (int y = 0; y < 720; y += 40) Box(0,y,1280,1,new Color(.09f,.12f,.16f));
        }
        void MainMenu()
        {
            GridBackground();
            Text("CB / CORE BRAWL",48,30,400,19,Mint,true); Text("LAN ARENA PROTOTYPE    /    01",840,34,390,13,Muted,false,TextAnchor.UpperRight);
            Text("ONE CORE.\nZERO MERCY.",64,115,710,76,Color.white,true);
            Box(68,319,60,4,Mint);
            Text("Build damage. Break the edge.\nClaim the core and turn the fight.",64,346,530,23,Muted);
            Text("2 PLAYERS     /     4 CLASSES     /     3 STOCKS",68,447,570,14,Mint,true);
            Box(762,124,450,474,Panel); Text("ENTER THE ARENA",792,150,385,25,Color.white,true);
            Text("Different PCs. Same network. One winner.",792,192,390,15,Muted);
            if (Button("HOST A LAN MATCH  →",792,240,390,58,Mint,true)) StartNetwork(true);
            Text("HOST IPv4 ADDRESS",794,319,380,11,Muted,true);
            GUI.SetNextControlName("IP");
            if (readOnlyPreview) Text(address,792,351,242,16,Muted);
            else address = GUI.TextField(new Rect(792,344,242,43),address,45);
            if (Button("JOIN  →",1046,344,136,43,Mint)) StartNetwork(false);
            Box(792,411,390,1,new Color(.18f,.23f,.29f));
            if (Button("SOLO PRACTICE  /  VS BOT",792,441,390,56,JobColors[0])) StartPractice();
            Text("No second PC? Test every class against AI.",794,514,390,14,Muted);
            DrawFighter(150,585,1.5f,0,1,0,false); DrawFighter(290,585,1.5f,1,1,0,false); DrawFighter(430,585,1.5f,2,-1,0,false); DrawFighter(570,585,1.5f,3,-1,0,false);
            Text(status,65,636,1150,16,JobColors[0]); Footer("A / D  MOVE     SPACE  DOUBLE JUMP     J  ATTACK     K  SPECIAL     L  DASH     I  ULTIMATE");
        }
        void Footer(string label)
        { Box(0,680,1280,40,new Color(.055f,.073f,.11f)); Text(label,32,692,1120,12,Muted); Text("F1  HELP",1140,690,110,12,Mint,true); }
        void LobbyUI()
        {
            Text("CB / SELECT FIGHTER",40,28,650,22,Mint,true);
            Text(practice ? "SOLO LAB" : "LAN / " + localIP + " :7777",610,31,625,13,Muted,false,TextAnchor.UpperRight);
            Text("CHOOSE YOUR EDGE.",40,79,850,42,Color.white,true);
            Text(status,42,138,1160,14,Muted);
            for (int j = 0; j < 4; j++)
            {
                float x = 40+j*305; bool selected = State.players[localPlayer].job == j;
                Color c = JobColors[j]; Box(x,185,285,326, selected ? Color.Lerp(Panel,c,.12f) : Panel); Box(x,185,285,selected ? 5 : 2,c);
                Text("0"+(j+1)+" / "+Roles[j],x+20,207,255,12,c,true);
                DrawFighter(x+142,316,2.25f,j,1,Time.unscaledTime,false);
                Text(ArenaSimulation.Names[j],x+20,374,260,27,Color.white,true);
                Text(Descriptions[j],x+20,417,255,14,Muted);
                Text(selected ? "● YOUR PICK" : "SELECT  →",x+20,477,255,13,selected ? Mint : c,true);
                if (!readOnlyPreview && GUI.Button(new Rect(x,185,285,326),GUIContent.none,GUIStyle.none)) SelectJob(j);
            }
            Text("ARENA",42,533,100,11,Muted,true);
            for (int m = 0; m < 3; m++)
            {
                GUI.enabled = practice || network.IsHost;
                if (Button(ArenaSimulation.MapNames[m],40+m*190,558,178,40,State.map == m ? Mint : Muted)) { State.map = chosenMap = m; State.players[0].ready = State.players[1].ready = false; if (practice) State.players[1].ready = true; }
                GUI.enabled = true;
            }
            var me = State.players[localPlayer]; var them = State.players[1-localPlayer];
            Text("P"+(localPlayer+1)+"  "+ArenaSimulation.Names[me.job]+(me.ready ? " / READY" : " / SELECTING"),645,535,320,13,Mint,true);
            Text(connected ? "P"+(2-localPlayer)+"  "+ArenaSimulation.Names[them.job]+(them.ready ? " / READY" : " / SELECTING") : "P2 / WAITING FOR CONNECTION",645,568,330,13,Muted);
            GUI.enabled = connected;
            if (Button(me.ready ? "CANCEL READY" : "READY TO BRAWL →",987,540,253,59,Mint,!me.ready)) SetReady();
            GUI.enabled = true;
            if (Button("← MAIN MENU",40,626,180,35,Muted)) Leave();
            Text("Both fighters must be ready.  •  Duplicate classes allowed.  •  Host selects arena.",250,635,980,13,Muted);
            Footer("SELECT A CLASS    /    READY UP    /    FIGHT FOR THE CORE");
        }
        Vector2 World(float x, float y) => new Vector2(640+x*43,425-y*43);
        void BattleUI()
        {
            // Layered city silhouette and arena grid.
            for (int i = 0; i < 23; i++) { float h = 50+(i*73%150); Box(i*62,538-h,45,h,new Color(.055f,.082f,.12f)); Box(i*62+8,555-h,3,15,new Color(.12f,.2f,.24f)); }
            for (int x = 38; x < 1280; x += 86) Box(x,160,1,430,new Color(.065f,.095f,.13f));
            Text(ArenaSimulation.MapNames[State.map]+"  /  "+(practice ? "PRACTICE" : "LAN MATCH"),430,29,420,12,Muted,true,TextAnchor.UpperCenter);
            int seconds = Mathf.FloorToInt(State.time); Text((seconds/60).ToString("00")+":"+(seconds%60).ToString("00"),480,49,320,35,Color.white,true,TextAnchor.UpperCenter);
            Text(State.coreHP > 0 ? "◆ CORE ONLINE" : "NEXT CORE  /  "+Mathf.CeilToInt(State.coreTimer)+"s",460,98,360,13,Mint,true,TextAnchor.UpperCenter);
            HUD(0,35); HUD(1,943);
            foreach (var p in ArenaSimulation.Platforms(State.map,State.time))
            {
                Vector2 v = World(p.x-p.w/2,p.y);
                Color c = p.warning ? JobColors[0] : p.fragile ? JobColors[1] : Mint;
                Box(v.x,v.y,p.w*43,17,new Color(.13f,.2f,.25f)); Box(v.x,v.y,p.w*43,3,c);
                Box(v.x+7,v.y+18,p.w*43-14,9,new Color(.065f,.105f,.14f));
                for (float xx = 10; xx < p.w*43-10; xx += 28) Box(v.x+xx,v.y+8,12,2,new Color(.25f,.35f,.4f));
                if (p.warning) Text("! UNSTABLE",v.x,v.y+32,p.w*43,11,JobColors[0],true,TextAnchor.UpperCenter);
            }
            if (State.coreHP > 0)
            {
                var pos = World(0,1.3f); float pulse = Mathf.Sin(Time.unscaledTime*4)*4;
                Circle(pos.x,pos.y,42+pulse,new Color(.3f,1,.7f,.08f)); Diamond(pos.x,pos.y,35,Mint); Diamond(pos.x,pos.y,18,Color.white);
                Text("ULT CORE",pos.x-80,pos.y-72,160,12,Mint,true,TextAnchor.UpperCenter);
                Box(pos.x-40,pos.y+39,80,5,Panel); Box(pos.x-40,pos.y+39,80*State.coreHP/100,5,Mint);
            }
            foreach (var s in State.shots)
            {
                var pos = World(s.x,s.y); Color c = JobColors[Mathf.Clamp(s.style,0,3)];
                Line(pos.x-s.vx*.9f,pos.y+s.vy*.9f,pos.x,pos.y,Mathf.Max(3,s.radius*40),new Color(c.r,c.g,c.b,.4f));
                Circle(pos.x,pos.y,Mathf.Max(4,s.radius*43),c); Circle(pos.x,pos.y,Mathf.Max(2,s.radius*22),Color.white);
            }
            for (int i = 0; i < 2; i++)
            {
                var p = State.players[i]; var pos = World(p.x,p.y);
                if (p.invincible <= 0 || ((int)(Time.unscaledTime*14)%2 == 0)) DrawFighter(pos.x,pos.y,1,p.job,p.face,p.animation>0 ? 1 : 0,p.ultimate);
                Text("P"+(i+1)+(i == localPlayer ? " / YOU" : practice ? " / BOT" : ""),pos.x-65,pos.y-65,130,11,i==0 ? Mint : JobColors[3],true,TextAnchor.UpperCenter);
            }
            foreach (var p in State.pulses)
            {
                var pos = World(p.x,p.y); Color c = p.style < 2 ? (p.style == 0 ? Mint : JobColors[3]) : JobColors[(p.style-2)%4];
                c.a = p.life*1.8f; float r = p.radius*43*(1.3f-p.life);
                for (int k = 0; k < 9; k++) { float angle = k*Mathf.PI*2/9; Line(pos.x+Mathf.Cos(angle)*r*.4f,pos.y+Mathf.Sin(angle)*r*.4f,pos.x+Mathf.Cos(angle)*r,pos.y+Mathf.Sin(angle)*r,3,c); }
            }
            Box(0,654,1280,2,new Color(.5f,.2f,.22f));
            Text(State.notice,280,610,720,17,Mint,true,TextAnchor.UpperCenter);
            Footer("A D  MOVE     SPACE  DOUBLE JUMP     J  ATTACK     K  SPECIAL     L  DODGE     I  ULT");
            if (Button("LEAVE",1137,625,107,35,Muted)) Leave();
            if (State.phase == 1)
            { Box(430,233,420,184,new Color(.025f,.04f,.07f,.94f)); Text("GET READY",430,254,420,18,Mint,true,TextAnchor.UpperCenter); Text(Mathf.CeilToInt(State.countdown).ToString(),430,284,420,78,Color.white,true,TextAnchor.UpperCenter); }
            if (State.phase == 3) ResultsUI();
        }
        void HUD(int i, float x)
        {
            var p = State.players[i]; Color c = i==0 ? Mint : JobColors[3];
            Box(x,24,302,128,Panel); Box(x,24,4,128,c);
            Text("P"+(i+1)+"  /  "+ArenaSimulation.Names[p.job],x+19,35,260,13,c,true);
            Text(Mathf.FloorToInt(p.damage)+"%",x+16,53,190,49,p.damage>100 ? JobColors[3] : Color.white,true);
            for (int k = 0; k < 3; k++) Diamond(x+212+k*28,80,12,k<p.stocks ? c : new Color(.18f,.22f,.28f));
            Text(p.ultimate ? "I  /  ULTIMATE READY" : "K  "+(p.specialCD<=0 ? "READY" : p.specialCD.ToString("0.0")+"s")+"    L  "+(p.dashCD<=0 ? "READY" : p.dashCD.ToString("0.0")+"s"),x+19,123,274,12,p.ultimate ? Mint : Muted,true);
        }
        void DrawFighter(float x, float y, float scale, int job, int face, float pose, bool ult)
        {
            void B(float a,float b,float w,float h,Color c) => Box(x+a*scale,y+b*scale,w*scale,h*scale,c);
            void C(float a,float b,float r,Color c) => Circle(x+a*scale,y+b*scale,r*scale,c);
            void D(float a,float b,float r,Color c) => Diamond(x+a*scale,y+b*scale,r*scale,c);
            void L(float a,float b,float d,float e,float w,Color c) => Line(x+a*scale,y+b*scale,x+d*scale,y+e*scale,w*scale,c);
            Color c = JobColors[job];
            if (ult) C(0,0,39,new Color(.5f,1,.7f,.19f));
            C(0,30,18,new Color(0,0,0,.25f));
            B(-14,-5,28,28,c); B(-11,23,8,10,new Color(.3f,.36f,.45f)); B(3,23,8,10,new Color(.3f,.36f,.45f));
            B(-16,-31,32,25,Color.Lerp(c,Color.white,.22f)); B(-12,-20,24,7,Ink); B(face>0 ? 3 : -9,-18,6,3,Color.white);
            if (job == 0) { B(-18,-8,10,15,new Color(.6f,.7f,.75f)); L(face*19,10,face*(pose>0 ? 59 : 30),pose>0 ? -4 : -40,7,new Color(.87f,.93f,.95f)); B(face*18-7,3,19,5,c); }
            if (job == 1) { B(-16,-28,32,5,new Color(.26f,.17f,.48f)); L(-face*12,-26,-face*38,-15,6,c); L(face*17,10,face*36,-13,4,Color.white); }
            if (job == 2) { B(-19,7,38,19,Color.Lerp(c,Ink,.3f)); D(0,-39,23,c); L(face*23,27,face*23,-29,4,new Color(.5f,.6f,.7f)); C(face*23,-34,8,Mint); }
            if (job == 3) { B(-20,-33,40,6,c); B(face>0 ? 12 : -37,0,25,9,new Color(.7f,.78f,.85f)); B(face>0 ? 14 : -21,7,7,9,c); }

        }
        void ResultsUI()
        {
            Box(0,0,1280,680,new Color(.02f,.03f,.06f,.86f));
            Text("MATCH COMPLETE",340,174,600,16,Mint,true,TextAnchor.UpperCenter);
            Text("PLAYER "+(State.winner+1)+" WINS",240,216,800,61,Color.white,true,TextAnchor.UpperCenter);
            Text(ArenaSimulation.Names[State.players[State.winner].job]+"  /  THE ARENA IS YOURS",340,309,600,17,Muted,true,TextAnchor.UpperCenter);
            if (practice || network.IsHost)
            { if (Button("REMATCH / SELECT FIGHTER",420,393,440,57,Mint,true)) { simulation.Lobby(); if (practice) State.players[1].ready=true; } }
            else Text("Waiting for host to open the next round…",370,410,540,17,Mint,false,TextAnchor.UpperCenter);
            if (Button("RETURN TO MAIN MENU",420,470,440,49,Muted)) Leave();
        }
        void HelpUI()
        {
            Box(0,0,1280,720,new Color(.01f,.02f,.04f,.95f));
            Text("FIELD MANUAL",200,92,880,42,Mint,true);
            Text("A / D      Move\nSPACE   Jump / double jump\nJ             Basic attack\nK             Class special\nL             Dash + brief invulnerability\nI              Use claimed ultimate",200,177,500,23,Color.white);
            Text("THE RULES",750,182,330,17,Mint,true);
            Text("Damage increases knockback.\nSend your rival outside the arena.\nLose all 3 stocks and you lose.\n\nThe core spawns after 12 seconds.\nLand the final hit to claim an ultimate.\nA new core returns 22 seconds later.",750,221,350,19,Muted);
            Text("LAN: Host opens a room. On the other PC, enter the host IPv4 address and Join.\nUse the same LAN and permit the game on your private network (UDP 7777).",200,491,880,18,Muted);
            if (Button("BACK TO GAME / F1",200,606,880,49,Mint,true)) help=false;
            Text("Online matches keep running while this panel is open.",200,670,880,13,Muted,false,TextAnchor.UpperCenter);
        }
    }
}

