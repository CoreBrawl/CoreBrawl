using System.Globalization;
using UnityEngine;

namespace CoreBrawl
{
    // Image glyphs keep the printed lettering intact while values change.
    public sealed class BattleHudArt
    {
        public const string characters = "0123456789.%:×∞!";
        readonly Sprite[] numbers = Resources.LoadAll<Sprite>("BattleHud/Image_Numbers");
        readonly Sprite[] labels = Resources.LoadAll<Sprite>("CharacterSelect/Image_LabelAtlas");
        readonly Texture2D plate = Resources.Load<Texture2D>("BattleHud/Image_KainHud");
        readonly Texture2D opponentPlate = Resources.Load<Texture2D>("BattleHud/Image_KainHudCOM");
        readonly Texture2D vesperPlate = Resources.Load<Texture2D>("BattleHud/Image_VesperHud");
        readonly Sprite vesperName = Find(Resources.LoadAll<Sprite>("CharacterSelect/Image_VesperName"),"Image_VesperName");
        readonly Texture2D orinPlate = Resources.Load<Texture2D>("BattleHud/Image_OrinHud");
        readonly Sprite orinName = Find(Resources.LoadAll<Sprite>("CharacterSelect/Image_OrinName"),"Image_OrinName");
        readonly Texture2D ruanPlate = Resources.Load<Texture2D>("BattleHud/Image_RuanHud");
        readonly Sprite ruanName = Find(Resources.LoadAll<Sprite>("CharacterSelect/Image_RuanName"),"Image_RuanName");
        readonly Texture2D taekPlate = Resources.Load<Texture2D>("BattleHud/Image_TaekHud");
        readonly Sprite taekName = Find(Resources.LoadAll<Sprite>("CharacterSelect/Image_TaekName"),"Image_TaekName");
        readonly Texture2D markers = Resources.Load<Texture2D>("BattleHud/Image_FighterMarkers");
        readonly Texture2D stockOrbs = Resources.Load<Texture2D>("BattleHud/Image_StockOrbs");
        readonly Texture2D you = Resources.Load<Texture2D>("CharacterSelect/Image_YouBorderBadge");
        readonly Texture2D countdownStamp = Resources.Load<Texture2D>("BattleHud/Image_CountdownStamp");
        readonly Texture2D brawlBanner = Resources.Load<Texture2D>("BattleHud/Image_BrawlBanner");
        public bool IsReady => numbers.Length == characters.Length && plate != null && opponentPlate != null &&
            labels.Length > 0 && countdownStamp != null && brawlBanner != null && markers != null && stockOrbs != null && you != null;

        public bool VesperReady => vesperPlate != null && vesperName != null;
        public bool OrinReady => orinPlate != null && orinName != null;
        public bool RuanReady => ruanPlate != null && ruanName != null;
        internal static readonly Color TaekAccent = new Color(.41f,.60f,.93f);
        public bool TaekReady => taekPlate != null && taekName != null;

        public static Vector2 CountdownPose(float age,float duration)
        {
            float settle=1-Mathf.Clamp01(age/.18f);
            return new Vector2(1+.12f*settle*settle*settle,
                Mathf.Clamp01(age/.06f)*Mathf.Clamp01((duration-age)/.16f));
        }
        public void Countdown(int phase,float remaining,float time)
        {
            bool counting=phase==1;
            if(!IsReady || (!counting && (phase!=2 || time>=.65f))) return;
            int digit=Mathf.Clamp(Mathf.CeilToInt(remaining),1,3);
            float age=counting ? Mathf.Ceil(remaining)-remaining : time;
            var pose=CountdownPose(age,counting ? 1 : .65f);
            var matrix=GUI.matrix; var color=GUI.color;
            try
            {
                if(counting)
                {
                    GUI.color=new Color(0,0,0,.16f);
                    GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);
                }
                GUI.matrix=matrix*Matrix4x4.TRS(new Vector3(640,290,0),Quaternion.identity,new Vector3(pose.x,pose.x,1));
                GUI.color=new Color(1,1,1,pose.y);
                if(counting)
                {
                    GUI.DrawTexture(new Rect(-140,-140,280,280),countdownStamp,ScaleMode.ScaleToFit,true);
                    Number(digit.ToString(CultureInfo.InvariantCulture),new Rect(-40,-68,80,136),new Color(.97f,.91f,.78f,pose.y));
                }
                else GUI.DrawTexture(new Rect(-320,-106,640,212),brawlBanner,ScaleMode.ScaleToFit,true);
            }
            finally { GUI.matrix=matrix; GUI.color=color; }
        }

        public static string Damage(float value) => Mathf.Max(0,value).ToString("0.0",CultureInfo.InvariantCulture)+"%";
        public static string Clock(float value)
        {
            int seconds=Mathf.Max(0,Mathf.FloorToInt(value));
            return (seconds/60).ToString("00",CultureInfo.InvariantCulture)+":"+(seconds%60).ToString("00",CultureInfo.InvariantCulture);
        }
        // Atlas rows are P1/P2, P3/P4, COM1/COM2 and COM3/DUMMY.
        public static int MarkerIndex(int slot, bool network, bool bots) =>
            network || slot == 0 ? slot : bots ? slot + 3 : 7;

        public void Marker(Rect rect,int index,bool local,bool panel = false)
        {
            if (markers == null) return;
            // Trim the gutters in the original 1254px print before the texture is downsampled.
            float top = 77 + (index / 2) * 297;
            var uv = new Rect((74 + index % 2 * 594) / 1254f,1 - (top+258) / 1254f,508/1254f,258/1254f);
            var old = GUI.color;
            GUI.color = local ? new Color(1,.62f,.22f) : Color.white;
            GUI.DrawTextureWithTexCoords(rect,markers,uv,true);
            GUI.color = old;
            if (local && panel && you != null)
                GUI.DrawTexture(new Rect(rect.xMax-2,rect.y+1,76,26),you);
        }

        public static int OrbIndex(int job) => job switch
        {
            0 => 0,
            ArenaSimulation.VesperJob => 1,
            ArenaSimulation.OrinJob => 2,
            ArenaSimulation.RuanJob => 3,
            ArenaSimulation.TaekJob => 4,
            _ => 5
        };

        public static Rect OrbRect(int index,int stocks)
        {
            int columns = Mathf.Max(3,Mathf.CeilToInt(Mathf.Sqrt(stocks*3f)));
            int rows = Mathf.Max(1,Mathf.CeilToInt(stocks/(float)columns));
            float size = Mathf.Min(25,Mathf.Min(81f/columns,26f/rows));
            return new Rect(264+index%columns*(size+2),657-rows*size*.5f+index/columns*size,size,size);
        }

        void Stocks(float x,Fighter fighter)
        {
            int cell = OrbIndex(fighter.job);
            var uv = new Rect(cell%3 / 3f,cell<3 ? .5f : 0,1f/3,.5f);
            for (int i = 0; i < fighter.stocks; i++)
            {
                var rect = OrbRect(i,fighter.stocks);
                rect.x += x;
                GUI.DrawTextureWithTexCoords(rect,stockOrbs,uv,true);
            }
        }
        static float Advance(char c) => c=='.' ? .22f : c==':' ? .3f : c=='%' || c=='∞' ? .85f : .62f;
        public static float Width(string value,float height)
        {
            float width=0; foreach(char c in value) width+=Advance(c)*height;
            return width;
        }
        static Sprite Find(Sprite[] sprites,string name)
        {
            foreach(var sprite in sprites) if(sprite.name==name) return sprite;
            return null;
        }
        static void Draw(Sprite sprite,Rect rect,Color tint)
        {
            if(sprite==null) return;
            var old=GUI.color; GUI.color=tint;
            var uv=sprite.rect; uv.x/=sprite.texture.width; uv.width/=sprite.texture.width;
            uv.y/=sprite.texture.height; uv.height/=sprite.texture.height;
            GUI.DrawTextureWithTexCoords(rect,sprite.texture,uv,true); GUI.color=old;
        }
        public void Paper(Rect rect)
        {
            GUI.DrawTextureWithTexCoords(rect,plate,new Rect(.32f,.12f,.53f,.21f),true);
        }
        public void Label(string name,Rect rect) => Draw(Find(labels,name),rect,Color.white);
        public void Number(string value,Rect bounds,Color tint)
        {
            float height=Mathf.Min(bounds.height,bounds.width/Width(value,1));
            float x=bounds.x, baseline=bounds.y+(bounds.height+height)*.5f;
            foreach(char c in value)
            {
                var glyph=Find(numbers,"Glyph_"+characters.IndexOf(c));
                float advance=Advance(c)*height;
                float h=height*(c=='.' ? .16f : c=='∞' ? .5f : c=='×' ? .6f : c==':' ? .7f : 1);
                float w=glyph==null ? 0 : Mathf.Min(advance*.94f,h*glyph.rect.width/glyph.rect.height);
                float y=baseline-h;
                if(c=='×' || c=='∞' || c==':') y=baseline-(height+h)*.5f;
                Draw(glyph,new Rect(x+(advance-w)*.5f,y,w,h),tint); x+=advance;
            }
        }
        public Texture2D Plate(int job, bool opponent) => job switch
        {
            ArenaSimulation.VesperJob => vesperPlate,
            ArenaSimulation.OrinJob => orinPlate,
            ArenaSimulation.RuanJob => ruanPlate,
            ArenaSimulation.TaekJob => taekPlate,
            _ => opponent ? opponentPlate : plate
        };

        public void Fighter(float x,Fighter fighter,bool opponent)
        {
            var background = Plate(fighter.job,opponent);
            if (background == null) return;
            GUI.DrawTexture(new Rect(x,550,420,140),background,ScaleMode.StretchToFill,true);
            Stocks(x,fighter);
            switch (fighter.job)
            {
                case ArenaSimulation.VesperJob: FighterPoster(x,fighter,vesperName,new Color(.34f,1f,.78f)); break;
                case ArenaSimulation.OrinJob: FighterPoster(x,fighter,orinName,new Color(.85f,.66f,1)); break;
                case ArenaSimulation.RuanJob: FighterPoster(x,fighter,ruanName,new Color(1,.39f,.43f)); break;
                case ArenaSimulation.TaekJob: FighterPoster(x,fighter,taekName,TaekAccent); break;
                default:
                    Number(Damage(fighter.damage),new Rect(x+142,597,230,36),opponent ? new Color(.94f,.22f,.05f) : new Color(1,.32f,.02f));
                    Label("KAIN",new Rect(x+142,650,43,18));
                    break;
            }
        }

        void FighterPoster(float x,Fighter fighter,Sprite name,Color color)
        {
            if (name == null) return;
            Number(Damage(fighter.damage),new Rect(x+142,597,128,36),color);
            bool taek = name == taekName;
            float nameHeight = taek ? 18 : 19;
            var nameArea = new Rect(x+142,taek ? 647 : 650,name.rect.width/name.rect.height*nameHeight,nameHeight);
            if (name == ruanName) nameArea.position += new Vector2(10,-2);
            Draw(name,nameArea,Color.white);
        }
    }
}
