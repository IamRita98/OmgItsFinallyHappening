using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Attach to any GameObject that has a Pathfinding component.
[RequireComponent(typeof(Pathfinding))]
public class PathDebugger : MonoBehaviour
{
    public bool showGrid = true;       // green = normal, yellow = difficult, red = impassable
    public bool showSearched = true;   // cells A* examined
    public bool showPath = true;       // route it chose
    public bool showCosts = true;      // G (travel cost) on searched cells
    public Color pathColor = Color.cyan;

    void OnDrawGizmos()
    {
        Pathfinding pf = GetComponent<Pathfinding>();

        if (showGrid && pf.Grid != null)
        {
            foreach (Cell c in pf.Grid)
            {
                Gizmos.color = c.cost >= 1000 ? Color.red : c.cost > 0 ? Color.yellow : Color.green;
                Gizmos.DrawSphere(c.worldPosition, 0.08f);
            }
        }

        if (pf.lastSearched == null) return; // no search yet

        foreach (Cell c in pf.lastSearched)
        {
            if (showSearched)
            {
                Gizmos.color = new Color(1f, 1f, 1f, 0.5f);
                Gizmos.DrawWireCube(c.worldPosition, Vector3.one * 0.8f);
            }
#if UNITY_EDITOR
            if (showCosts) Handles.Label(c.worldPosition, c.G.ToString("0"));
#endif
        }

        if (!showPath) return;

        Gizmos.color = pathColor;

        // lastPath runs from the start-up to the tile before the goal
        for (int i = 0; i < pf.lastPath.Count; i++)
        {
            Vector2 from = pf.lastPath[i].worldPosition;
            Vector2 to = i + 1 < pf.lastPath.Count ? pf.lastPath[i + 1].worldPosition : pf.lastGoal;
            Gizmos.DrawLine(from, to);
            Gizmos.DrawSphere(from, 0.15f);
        }

        // Goal marker: filled path color = found, magenta = no route
        Gizmos.color = pf.lastPath.Count > 0 ? pathColor : Color.magenta;
        Gizmos.DrawWireSphere(pf.lastGoal, 0.4f);
    }
}