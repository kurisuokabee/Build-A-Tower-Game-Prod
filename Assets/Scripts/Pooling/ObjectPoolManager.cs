
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance { get; private set; }

    [Header("Pool Settings")]
    [SerializeField] private int defaultCapacity = 10;
    [SerializeField] private int maxSize = 100;

    private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new();
    private readonly Dictionary<GameObject, GameObject> prefabLookup = new();
    private readonly Dictionary<GameObject, Transform> parentLookup = new();
    private readonly Dictionary<GameObject, PooledObject> pooledObjectLookup = new();

    private readonly HashSet<GameObject> objectsInPool = new();
    private readonly List<GameObject> preloadBuffer = new();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public GameObject GetObject(
        GameObject prefab,
        Vector3 position,
        Quaternion rotation)
    {
        if (prefab == null)
        {
            Debug.LogError("Cannot pool a null prefab!");
            return null;
        }

        if (!pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
        {
            pool = CreatePool(prefab);
            pools.Add(prefab, pool);
        }

        GameObject obj = pool.Get();

        obj.transform.SetParent(GetPoolParent(prefab));
        obj.transform.SetPositionAndRotation(position, rotation);

        if (pooledObjectLookup.TryGetValue(obj, out PooledObject pooledObject))
            pooledObject.OnSpawned();

        obj.SetActive(true);

        return obj;
    }

    public void ReturnObject(GameObject obj)
    {
        if (obj == null)
            return;

        if (!prefabLookup.TryGetValue(obj, out GameObject prefab))
        {
            Debug.LogWarning(
                $"{obj.name} was not created by ObjectPoolManager.",
                obj
            );
            return;
        }

        if (objectsInPool.Contains(obj))
            return;

        if (pools.TryGetValue(prefab, out ObjectPool<GameObject> pool))
            pool.Release(obj);
    }

    private ObjectPool<GameObject> CreatePool(GameObject prefab)
    {
        return new ObjectPool<GameObject>(
            () => CreateObject(prefab),

            obj =>
            {
                objectsInPool.Remove(obj);
            },

            obj =>
            {
                objectsInPool.Add(obj);

                if (pooledObjectLookup.TryGetValue(obj, out PooledObject pooledObject))
                {
                    obj.transform.SetParent(GetPoolParent(pooledObject.Prefab));
                }

                obj.SetActive(false);
            },

            obj =>
            {
                objectsInPool.Remove(obj);
                prefabLookup.Remove(obj);
                pooledObjectLookup.Remove(obj);
                Destroy(obj);
            },

            true,
            defaultCapacity,
            maxSize
        );
    }

    private GameObject CreateObject(GameObject prefab)
    {
        GameObject obj = Instantiate(prefab, transform);
        obj.SetActive(false);

        PooledObject pooledObject = obj.GetComponent<PooledObject>();

        if (pooledObject == null)
            pooledObject = obj.AddComponent<PooledObject>();

        pooledObject.SetPrefab(prefab);

        prefabLookup[obj] = prefab;
        pooledObjectLookup[obj] = pooledObject;

        return obj;
    }

    private Transform GetPoolParent(GameObject prefab)
    {
        if (parentLookup.TryGetValue(prefab, out Transform parent))
            return parent;

        GameObject container = new GameObject(prefab.name);
        container.transform.SetParent(transform);

        parentLookup.Add(prefab, container.transform);

        return container.transform;
    }

    public void Preload(GameObject prefab, int count)
    {
        if (prefab == null || count <= 0)
            return;

        preloadBuffer.Clear();

        for (int i = 0; i < count; i++)
        {
            GameObject obj = GetObject(
                prefab,
                Vector3.zero,
                Quaternion.identity
            );

            if (obj != null)
                preloadBuffer.Add(obj);
        }

        foreach (GameObject obj in preloadBuffer)
            ReturnObject(obj);

        preloadBuffer.Clear();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        foreach (ObjectPool<GameObject> pool in pools.Values)
            pool.Clear();

        pools.Clear();
        prefabLookup.Clear();
        pooledObjectLookup.Clear();
        parentLookup.Clear();
        objectsInPool.Clear();
        preloadBuffer.Clear();
    }
}
