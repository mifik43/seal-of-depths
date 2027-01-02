using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    public static class Geometry
    {
        public static GameObject Group(string name, Transform parent, Vector3 local)
        {
            var obj = new GameObject(name);
            if (parent) obj.transform.SetParent(parent, false);
            obj.transform.localPosition = local;
            return obj;
        }

        public static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 pos,
            Vector3 scale, Material mat, bool solid = false, Vector3? euler = null)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;
            if (euler.HasValue) obj.transform.localRotation = Quaternion.Euler(euler.Value);
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            // CreatePrimitive creates its matching native collider dynamically.
            // Keep a real runtime reference to SphereCollider in IL2CPP players.
            // Unity documents that these component types can otherwise be stripped.
            Collider col = type==PrimitiveType.Sphere ? (Collider)obj.GetComponent<SphereCollider>() : obj.GetComponent<Collider>();
            if (!solid && col) { col.enabled = false; if (Application.isPlaying) UnityEngine.Object.Destroy(col); else UnityEngine.Object.DestroyImmediate(col); }
            return obj;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size,
            Material mat, bool solid = false, Vector3? euler = null) =>
            Part(name, PrimitiveType.Cube, parent, pos, size, mat, solid, euler);
        public static GameObject Cylinder(string name, Transform parent, Vector3 pos, float radius, float height, Material mat, Vector3? euler = null) =>
            Part(name, PrimitiveType.Cylinder, parent, pos, new Vector3(radius * 2, height * .5f, radius * 2), mat, false, euler);
        public static GameObject Ball(string name, Transform parent, Vector3 pos, Vector3 diameters, Material mat) =>
            Part(name, PrimitiveType.Sphere, parent, pos, diameters, mat);

        public static GameObject MeshObject(string name, Transform parent, Vector3 pos, Mesh mesh, Material material, bool collide = false)
        {
            var n = Group(name, parent, pos);
            n.AddComponent<MeshFilter>().sharedMesh = mesh;
            n.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collide) n.AddComponent<MeshCollider>().sharedMesh = mesh;
            return n;
        }

        // Real terrain vertices, normals and world-repeat UVs. Geometry/collision use same mesh.
        public static Mesh Terrain(float w, float d, int nx, int nz, Func<float, float, float> height, float uvScale = .45f)
        {
            var vertices = new List<Vector3>(nx * nz);
            var uv = new List<Vector2>(nx * nz);
            var tri = new List<int>((nx - 1) * (nz - 1) * 6);
            for (var z = 0; z < nz; z++)
            for (var x = 0; x < nx; x++)
            {
                var px = -w * .5f + w * x / (nx - 1);
                var pz = -d * .5f + d * z / (nz - 1);
                vertices.Add(new Vector3(px, height(px, pz), pz));
                uv.Add(new Vector2(px * uvScale, pz * uvScale));
            }
            for (var z = 0; z < nz - 1; z++)
            for (var x = 0; x < nx - 1; x++)
            {
                var i = z * nx + x;
                tri.Add(i); tri.Add(i + nx); tri.Add(i + 1);
                tri.Add(i + 1); tri.Add(i + nx); tri.Add(i + nx + 1);
            }
            return Make("Rolling terrain", vertices, uv, tri);
        }

        // Continuous curved furniture and architectural profiles.
        public static Mesh Lathe(string name, Vector2[] rows, int sides = 24)
        {
            if (rows == null || rows.Length < 2 || sides < 3) throw new ArgumentException("Invalid profile");
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (var row = 0; row < rows.Length; row++)
            for (var i = 0; i <= sides; i++)
            {
                var a = (float)i / sides * Mathf.PI * 2;
                v.Add(new Vector3(Mathf.Cos(a) * rows[row].x, rows[row].y, Mathf.Sin(a) * rows[row].x));
                uv.Add(new Vector2((float)i / sides, rows[row].y));
            }
            for (var row = 0; row < rows.Length - 1; row++)
            for (var i = 0; i < sides; i++)
            {
                var a = row * (sides + 1) + i; var b = a + sides + 1;
                t.Add(a); t.Add(b); t.Add(a + 1);
                t.Add(a + 1); t.Add(b); t.Add(b + 1);
            }
            return Make(name, v, uv, t);
        }

        public static Mesh Gable(float width, float depth, float rise)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            // Independent faces yield proper normals and texture orientation.
            Quad(v, uv, t, new Vector3(-width/2,0,-depth/2),new Vector3(-width/2,0,depth/2),new Vector3(0,rise,depth/2),new Vector3(0,rise,-depth/2),new Vector2(3,3));
            Quad(v, uv, t, new Vector3(0,rise,-depth/2),new Vector3(0,rise,depth/2),new Vector3(width/2,0,depth/2),new Vector3(width/2,0,-depth/2),new Vector2(3,3));
            return Make("Gabled roof",v,uv,t);
        }
        public static void Quad(List<Vector3> v,List<Vector2> uv,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 repeat)
        {
            var i=v.Count; v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            uv.Add(Vector2.zero);uv.Add(new Vector2(0,repeat.y));uv.Add(repeat);uv.Add(new Vector2(repeat.x,0));
            t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);
        }
        public static Mesh Make(string name, List<Vector3> vertices, List<Vector2> uv, List<int> triangles)
        {
            var m = new Mesh { name=name, indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16 };
            m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(triangles,0);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            return m;
        }
        public static GameObject Scan(string name, GameObject prefab, Transform parent, Vector3 p, float wantedHeight, Material mat, bool solid=false)
        {
            if (!prefab) throw new InvalidOperationException("Missing scanned model "+name);
            var holder=Group(name,parent,p);
            var model=UnityEngine.Object.Instantiate(prefab,holder.transform,false);
            var renderers=model.GetComponentsInChildren<Renderer>();
            if(renderers.Length==0) throw new InvalidOperationException("Empty scanned model "+name);
            Bounds b=renderers[0].bounds;foreach(var r in renderers){b.Encapsulate(r.bounds);var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=mat;r.sharedMaterials=mats;}
            var scale=wantedHeight/Mathf.Max(.001f,b.size.y);
            model.transform.localScale*=scale;
            b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
            model.transform.position += new Vector3(holder.transform.position.x-b.center.x,holder.transform.position.y-b.min.y,holder.transform.position.z-b.center.z);
            if(solid){var c=holder.AddComponent<BoxCollider>();c.center=new Vector3(0,wantedHeight*.5f,0);c.size=new Vector3(Mathf.Max(.3f,b.size.x),wantedHeight,Mathf.Max(.3f,b.size.z));}
            return holder;
        }
    }
}
