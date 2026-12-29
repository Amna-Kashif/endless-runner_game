using System.Collections.Generic;
using UnityEngine;

namespace SkylineEscape
{
    /// <summary>Simple prefab pool. One instance per prefab; avoids Instantiate/Destroy at runtime.</summary>
    public class ObjectPool
    {
        readonly GameObject prefab;
        readonly Transform root;
        readonly Stack<GameObject> free = new Stack<GameObject>();

        public ObjectPool(GameObject prefab, Transform root, int prewarm = 0)
        {
            this.prefab = prefab;
            this.root = root;
            for (int i = 0; i < prewarm; i++) free.Push(Create());
        }

        GameObject Create()
        {
            var go = Object.Instantiate(prefab, root);
            go.SetActive(false);
            return go;
        }

        public GameObject Get(Vector3 pos, Quaternion rot)
        {
            var go = free.Count > 0 ? free.Pop() : Create();
            go.transform.SetPositionAndRotation(pos, rot);
            go.SetActive(true);
            return go;
        }

        public void Release(GameObject go)
        {
            go.SetActive(false);
            go.transform.SetParent(root, false);
            free.Push(go);
        }
    }
}
