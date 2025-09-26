using System.Collections.Generic;
using UnityEngine;

public class TempDebugger : MonoBehaviour
{
    public Graph graph;
    public BrushWheel fl;
    public BrushWheel fr;
    public BrushWheel rl;
    public BrushWheel rr;

    private void Start()
    {
        graph.series = new List<Graph.Series> {
        new Graph.Series { name = "FL", lineColor = Color.cyan, lineThickness = 2f },
        new Graph.Series { name = "FR", lineColor = Color.red, lineThickness = 2f },
        new Graph.Series { name = "RL", lineColor = Color.green, lineThickness = 2f },
        new Graph.Series { name = "RR", lineColor = Color.yellow, lineThickness = 2f }

        };

    }

    private void FixedUpdate()
    {
       
    }
}

