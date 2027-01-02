using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Harameya.Cast.Editor
{
    /// <summary>Reads the tailored bodies written by ArtSource/Cast/build_cast.py and people.py (WSBD v3 adds picture coordinates and a layer; v1 had no cut coordinates). Python is never needed to build the game.</summary>
    public class CastBodyData
    {
        public readonly CastRigData Rig = new();
        Vector3[] _v, _n, _cut, _uv; Color[] _c; Vector2[] _m; BoneWeight[] _w; int[] _t;

        public static CastBodyData Read(string name)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), "Assets/CastUnit/Data/Bodies", name + ".wsbd.bytes");
            using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(path)));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "WSBD") throw new InvalidDataException(path);
            int version = r.ReadInt32(); if (version < 1 || version > 3) throw new InvalidDataException(path);
            int vc = r.ReadInt32(), ic = r.ReadInt32(), bc = r.ReadInt32();
            var d = new CastBodyData { _v = new Vector3[vc], _n = new Vector3[vc], _cut = new Vector3[vc], _uv = new Vector3[vc], _c = new Color[vc], _m = new Vector2[vc], _w = new BoneWeight[vc], _t = new int[ic] };
            Vector3 V() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var g = d.Rig; g.Names = new string[bc]; g.BindPos = new Vector3[bc]; g.BindRot = new Quaternion[bc]; g.Rest = new Vector3[bc];
            for (int i = 0; i < bc; i++)
            {
                g.Names[i] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); g.BindPos[i] = V();
                Vector3 a = V(), b = V(), c = V();      // matrix rows; the columns are the bone axes
                g.BindRot[i] = Quaternion.LookRotation(new Vector3(a.z, b.z, c.z), new Vector3(a.y, b.y, c.y));
            }
            g.Scale = r.ReadSingle(); g.HeadBack = r.ReadSingle();
            for (int i = 0; i < bc; i++) g.Rest[i] = V();
            for (int i = 0; i < vc; i++)
            {
                d._v[i] = V(); d._n[i] = V(); d._c[i] = new Color(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                d._m[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); d._cut[i] = version > 1 ? V() : d._v[i]; if (version > 2) d._uv[i] = V();
            }
            for (int i = 0; i < vc; i++) { var b = r.ReadBytes(4); d._w[i].boneIndex0 = b[0]; d._w[i].boneIndex1 = b[1]; d._w[i].boneIndex2 = b[2]; d._w[i].boneIndex3 = b[3]; }
            for (int i = 0; i < vc; i++) { d._w[i].weight0 = r.ReadSingle(); d._w[i].weight1 = r.ReadSingle(); d._w[i].weight2 = r.ReadSingle(); d._w[i].weight3 = r.ReadSingle(); }
            for (int i = 0; i < ic; i++) d._t[i] = r.ReadInt32();
            if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException("Trailing bytes in " + path);
            return d;
        }

        public Mesh Mesh(string name, string[] bones)
        {
            var map = new int[Rig.Names.Length];
            for (int i = 0; i < map.Length; i++) map[i] = Array.IndexOf(bones, Rig.Names[i]);
            var w = (BoneWeight[])_w.Clone();
            int M(int i, float k)
            {
                if (map[i] >= 0) return map[i];
                if (k > .02f) throw new InvalidDataException($"{name}: weight on missing bone {Rig.Names[i]}");
                return 0;
            }
            for (int i = 0; i < w.Length; i++)
            {
                var b = w[i];
                b.boneIndex0 = M(b.boneIndex0, b.weight0); b.boneIndex1 = M(b.boneIndex1, b.weight1); b.boneIndex2 = M(b.boneIndex2, b.weight2); b.boneIndex3 = M(b.boneIndex3, b.weight3);
                w[i] = b;
            }
            var mesh = new Mesh { name = name, indexFormat = _v.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(_v); mesh.SetNormals(_n); mesh.SetColors(_c); mesh.SetUVs(0, _uv); mesh.SetUVs(1, _m); mesh.SetUVs(2, _cut);
            mesh.SetTriangles(_t, 0); mesh.boneWeights = w;
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bind.Length; i++) { int j = Rig.Find(bones[i]); bind[i] = Matrix4x4.TRS(Rig.BindPos[j], Rig.BindRot[j], Vector3.one).inverse; }
            mesh.bindposes = bind; mesh.RecalculateBounds();
            return mesh;
        }
    }
}
