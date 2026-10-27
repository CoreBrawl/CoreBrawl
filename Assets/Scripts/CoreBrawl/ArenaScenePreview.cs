using UnityEngine;

namespace CoreBrawl
{
    /// <summary>Scene-view visualization of the same arena data used by simulation. Not a level editor.</summary>
    public class ArenaScenePreview : MonoBehaviour
    {
        [Range(0, 2)] public int map;
        [Range(0, 20)] public float previewTime;
        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            Gizmos.color = new Color(.04f,.065f,.10f);
            Gizmos.DrawCube(new Vector3(0,1,1),new Vector3(30,18,.1f));
            foreach (var p in ArenaSimulation.Platforms(map,previewTime))
            {
                Gizmos.color = p.warning ? new Color(1,.5f,.2f) : new Color(.51f,1,.76f);
                Gizmos.DrawCube(new Vector3(p.x,p.y-.15f,0), new Vector3(p.w,.3f,.2f));
            }
            FighterPreview(-4, new Color(1,.64f,.34f));
            FighterPreview(4, new Color(.38f,.8f,1));
            Gizmos.color = new Color(.51f,1,.76f); Gizmos.DrawSphere(new Vector3(0,1.3f,0),.5f);
            Gizmos.color = new Color(1,.3f,.4f); Gizmos.DrawWireCube(new Vector3(0,1.75f,0),new Vector3(27.6f,18.5f,.1f));
#if UNITY_EDITOR
            var style = new GUIStyle(UnityEditor.EditorStyles.boldLabel) { fontSize = 16 };
            style.normal.textColor = Color.white;
            UnityEditor.Handles.Label(new Vector3(-7,6,0),"CORE BRAWL / " + ArenaSimulation.MapNames[map],style);
            UnityEditor.Handles.Label(new Vector3(-7,5,0),"Arena layout preview - press Play to run the game",style);
            UnityEditor.Handles.Label(new Vector3(-4,2,0),"P1 / WARRIOR",style);
            UnityEditor.Handles.Label(new Vector3(4,2,0),"P2 / MAGE",style);
            UnityEditor.Handles.Label(new Vector3(-1,2.5f,0),"ULT CORE",style);
#endif
        }
        static void FighterPreview(float x, Color color)
        {
            Gizmos.color = color;
            Gizmos.DrawCube(new Vector3(x,1.1f,0),new Vector3(.65f,1.2f,.2f));
            Gizmos.color = Color.white;
            Gizmos.DrawCube(new Vector3(x+.15f,1.4f,-.15f),new Vector3(.17f,.1f,.1f));
        }
    }
}
