using NUnit.Framework;
using UnityEngine;
namespace SealUnity.Tests
{
    public sealed class DemoTests
    {
        [Test] public void ChestRequiresQuestAndPaysOnlyOnce()
        {
            var q=new DemoProgress();Assert.IsFalse(q.OpenChest());Assert.AreEqual(0,q.Gold);
            Assert.IsTrue(q.Accept());Assert.IsFalse(q.Accept());
            Assert.IsTrue(q.OpenChest());Assert.IsFalse(q.OpenChest());Assert.AreEqual(25,q.Gold);
            Assert.IsTrue(q.Complete());Assert.IsFalse(q.Complete());Assert.AreEqual(55,q.Gold);
        }
        [Test] public void CompletionRequiresSeal()
        {
            var q=new DemoProgress();Assert.IsFalse(q.Complete());q.Accept();Assert.IsFalse(q.Complete());
        }
        [Test] public void TerrainIsIndexedAndGrounded()
        {
            var mesh=Geometry.Terrain(10,8,11,9,DemoWorld.Height);
            Assert.AreEqual(99,mesh.vertexCount);Assert.AreEqual(10*8*6,mesh.triangles.Length);
            Assert.AreEqual(0f,DemoWorld.Height(0,-12),1e-4);
            Assert.AreEqual(0f,DemoWorld.Height(0,22),1e-4);
            foreach(var n in mesh.normals)Assert.IsTrue(n.y>0);
            Object.DestroyImmediate(mesh);
        }
        [Test] public void LatheHasRealUvAndSurface()
        {
            var mesh=Geometry.Lathe("fixture",new[]{new Vector2(.5f,0),new Vector2(.8f,1),new Vector2(.02f,2)},12);
            Assert.AreEqual(39,mesh.vertexCount);Assert.AreEqual(144,mesh.triangles.Length);
            Assert.AreEqual(mesh.vertexCount,mesh.uv.Length);Assert.Greater(mesh.bounds.size.y,1.9f);
            Object.DestroyImmediate(mesh);
        }
        [Test] public void RoofIsRealGable()
        {
            var mesh=Geometry.Gable(6,5,2);
            Assert.AreEqual(8,mesh.vertexCount);Assert.AreEqual(12,mesh.triangles.Length);
            Assert.AreEqual(2,mesh.bounds.size.y,1e-3);
            foreach(var normal in mesh.normals)Assert.IsTrue(normal.y>0);
            Object.DestroyImmediate(mesh);
        }
    }
}
