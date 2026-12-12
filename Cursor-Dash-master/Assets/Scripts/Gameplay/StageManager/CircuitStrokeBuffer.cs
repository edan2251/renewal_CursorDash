using System.Collections.Generic;
using UnityEngine;

/// <summary>Reusable stroke vertices only. Shared by live circuits and static editor rendering.</summary>
public sealed class CircuitStrokeBuffer
{
    private readonly List<Vector3> vertices=new List<Vector3>(6000);
    private readonly List<Vector4> uv=new List<Vector4>(6000);
    private readonly List<Vector2> screen=new List<Vector2>(6000);private readonly List<Color> colors=new List<Color>(6000);private readonly List<int> triangles=new List<int>(9000);
    // Viewport position = camera world-to-clip, divided by w. Same result as Camera.WorldToViewportPoint (x, y),
    // without one native call per vertex (thousands per frame). Taken once per rebuild, after Clear().
    private Camera projected;private Matrix4x4 worldToClip;
    public void Clear(){vertices.Clear();uv.Clear();screen.Clear();colors.Clear();triangles.Clear();projected=null;}
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,int kind,Camera camera,Color? endTint=null,Vector2 laserDepths=default)
    {
        if(camera!=projected){projected=camera;worldToClip=camera.projectionMatrix*camera.worldToCameraMatrix;}
        int n=vertices.Count;Add(a,-1,-1,tint,laserDepths.x);Add(b,-1,1,tint,laserDepths.x);
        Add(c,1,1,endTint??tint,laserDepths.y);Add(d,1,-1,endTint??tint,laserDepths.y);
        void Add(Vector3 p,float x,float y,Color color,float depth){vertices.Add(p);uv.Add(new Vector4(x,y,kind,depth));screen.Add(Viewport(p));colors.Add(color);}
        triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);triangles.Add(n);triangles.Add(n+2);triangles.Add(n+3);
    }
    private Vector2 Viewport(Vector3 p)
    {
        var m=worldToClip;
        float x=m.m00*p.x+m.m01*p.y+m.m02*p.z+m.m03,y=m.m10*p.x+m.m11*p.y+m.m12*p.z+m.m13,w=m.m30*p.x+m.m31*p.y+m.m32*p.z+m.m33;
        return new Vector2(x/w*.5f+.5f,y/w*.5f+.5f);
    }
    public void Upload(Mesh mesh){mesh.Clear();mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetUVs(1,screen);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();}
}
