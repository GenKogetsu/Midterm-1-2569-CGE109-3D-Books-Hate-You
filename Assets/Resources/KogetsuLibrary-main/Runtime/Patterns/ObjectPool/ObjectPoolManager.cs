using Kogetsu.Library.Attribute;

namespace Kogetsu.Library.DesignPatternCore
{
    #region Documentation - XML
    /// <summary>
    /// <para> Summary : </para>
    /// <para> (TH) : ศูนย์กลางจัดการ Object Pool ทั้งหมดในเกม คอยเริ่มการทำงานและกระจายคำสั่ง Get/Release </para>
    /// <para> (EN) : Central Object Pool manager handling initialization and Get/Release requests. </para>
    /// </summary>
    #endregion
    [CreateHierarchyMenu("KogetsuLibrary/DesignPattern")]
    public sealed class ObjectPoolManager : Singleton<ObjectPoolManager>, IObjectPoolService
    {
        [Header("Debug")]
        [SerializeField] private bool _debugLog;

        [Header("Pool Data Configuration")]
        [SerializeField , EditOnInspector] private List<PoolTableDataSO> _poolTables = new();

        private readonly Dictionary<string, ObjectPool<Transform>> _poolDictionary = new();
        private readonly HashSet<string> _dontReturnPoolOnLoad = new();

        private void OnEnable()
        {
            if (EventBus.Instance)
                EventBus.Instance.Subscribe<LoadSceneEvent>(OnLoadSceneEvent);
        }

        private void OnDisable()
        {
            if (EventBus.Instance)
                EventBus.Instance.Unsubscribe<LoadSceneEvent>(OnLoadSceneEvent);
        }

        #region Documentation - XML
        /// <summary>
        /// <para> Summary : </para>
        /// <para> (TH) : เริ่มต้นระบบและเตรียมค่าเริ่มต้นสำหรับทุก Pool ที่ระบุไว้ </para>
        /// <para> (EN) : Initializes the system and pre-warms all configured pools. </para>
        /// </summary>
        #endregion
        protected override void Awake()
        {
            base.Awake();
            ExecuteInitialize();
        }

        #region Documentation - XML
        /// <summary>
        /// <para> Summary : </para>
        /// <para> (TH) : ดึง Object จาก Pool ออกมาใช้งานตามชื่อ Key (ชื่อ Prefab) </para>
        /// <para> (EN) : Retrieves an object from the pool by key name. </para>
        /// </summary>
        #endregion
        public T Get<T>(string key, Vector3 position, Quaternion rotation) where T : MonoBehaviour
        {
            if (!_poolDictionary.TryGetValue(key, out var pool))
            {
#if UNITY_EDITOR
                Debug.LogError($"<b><color=#FF5252>[Pool Get Fail]</color></b> Key: <b>{key}</b> not found!");
#endif
                return null;
            }

            var item = pool.Get();

            if (item == null) return null;

            item.SetPositionAndRotation(position, rotation);
            item.gameObject.SetActive(true);
            return item.GetComponent<T>();
        }

        public bool TryRelease(Component item)
        {
            if (item == null)
                return false;

            foreach (var entry in _poolDictionary)
            {
                if (!entry.Value.ContainsActive(item.transform))
                    continue;

                Release(entry.Key, item);
                return true;
            }

            return false;
        }

        #region Documentation - XML
        /// <summary>
        /// <para> Summary : </para>
        /// <para> (TH) : ส่งคืน Object กลับเข้า Pool เมื่อเลิกใช้งาน พร้อมระบบควบคุมจำนวนเกินขีดจำกัด </para>
        /// <para> (EN) : Returns an object to the pool with capacity control logic. </para>
        /// </summary>
        #endregion
        public void Release(string key, Component item)
        {
            if (item == null) return;

            if (!_poolDictionary.TryGetValue(key, out var pool))
            {
                Destroy(item.gameObject);
#if UNITY_EDITOR
                if (_debugLog)
                    Debug.LogWarning($"<b><color=#FF1744>[Pool Error]</color></b> Key <b>{key}</b> not found during release! Destroying object.");
#endif
                return;
            }

            item.gameObject.SetActive(false);

            if (pool.InactiveCount >= pool.MaxSize)
            {
                pool.DestroyItem(item.transform);
#if UNITY_EDITOR
                if (_debugLog)
                    Debug.Log($"<b><color=#F06292>[Pool Capacity Control]</color></b> <b>{key}</b> เกินค่า Max ({pool.MaxSize}) ทำลายทิ้งทันที");
#endif
                return;
            }

            pool.Return(item.transform);
#if UNITY_EDITOR
            if (_debugLog)
                Debug.Log($"<b><color=#69F0AE>[Pool Return]</color></b> <b>{key}</b> returned to pool.");
#endif
        }

        #region Documentation - XML
        /// <summary>
        /// <para> Summary : </para>
        /// <para> (TH) : เรียกใช้เพื่อเคลียร์ Object ทั้งหมดในฉากกลับเข้า Pool (แนะนำให้เรียกก่อนโหลด Scene ใหม่) </para>
        /// <para> (EN) : Returns all active objects from all pools back to their respective containers. </para>
        /// </summary>
        #endregion
        public void ReleaseAllPools()
        {
            ReturnPools(false);
#if UNITY_EDITOR
            if (_debugLog)
                Debug.Log("<b><color=#FFEB3B>[PoolManager]</color></b> Clear All Object To Pool");
#endif
        }

        private void OnLoadSceneEvent(LoadSceneEvent _)
        {
            ReturnPools(true);
        }

        #region Documentation - XML
        /// <summary>
        /// <para> Summary : </para>
        /// <para> (TH) : จุดกลางเรียกคืน object ที่ pool ติดตามว่า active; เมื่อ respectScenePolicy เป็น true จะข้าม key ที่ตั้ง DontReturnPoolOnload </para>
        /// <para> (EN) : Shared path for returning tracked active objects; when respectScenePolicy is true, keys marked DontReturnPoolOnload are skipped. </para>
        /// <para> Refactor : </para>
        /// <para> (TH) : รวม loop ของ ReleaseAllPools และการรับ LoadSceneEvent ให้ใช้ policy เดียวกัน </para>
        /// <para> (EN) : Consolidates the loops used by ReleaseAllPools and LoadSceneEvent handling behind one policy. </para>
        /// </summary>
        #endregion
        private void ReturnPools(bool respectScenePolicy)
        {
            foreach (var kvp in _poolDictionary)
            {
                if (respectScenePolicy && _dontReturnPoolOnLoad.Contains(kvp.Key))
                    continue;

                kvp.Value.ReturnAllActive();
            }
        }

        #region Documentation - XML
        /// <summary>
        /// <para> Summary : </para>
        /// <para> (TH) : ประมวลผลการสร้าง Pool และทำ Pre-warm ตามค่าที่กำหนดใน Configuration </para>
        /// <para> (EN) : Processes pool creation and pre-warms objects based on configuration data. </para>
        /// </summary>
        #endregion
        private void ExecuteInitialize()
        {
            foreach (var table in _poolTables)
            {
                if (table == null) continue;

                foreach (var entry in table.Entries)
                {
                    if (entry.Prefab == null) continue;

                    var key = entry.Prefab.name;

                    if (entry.DontReturnPoolOnload)
                        _dontReturnPoolOnLoad.Add(key);

                    if (_poolDictionary.ContainsKey(key)) continue;

                    var containerObj = new GameObject($"Pool_{key}");
                    containerObj.transform.SetParent(transform);

                    ObjectPool<Transform> pool = new(
                        entry.Prefab.transform,
                        entry.MaxSize,
                        entry.LimitOverPercent,
                        containerObj.transform
                    );

#if UNITY_EDITOR
                    pool.IsDebugEnabled = () => _debugLog;
#endif
                    _poolDictionary.Add(key, pool);

                    var countToPreWarm = Mathf.Min(entry.InitialSize, entry.MaxSize);
                    pool.Prewarm(countToPreWarm);

#if UNITY_EDITOR
                    if (_debugLog)
                        Debug.Log($"<b><color=#4FC3F7>[Pool Initialized]</color></b> <b>{key}</b> (Init: {countToPreWarm} | Max: {entry.MaxSize})");
#endif
                }
            }
        }
    }
}
