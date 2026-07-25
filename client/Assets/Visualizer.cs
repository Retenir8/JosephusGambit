using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class Visualizer : MonoBehaviour
{
    public static Visualizer Instance; // 单例，方便全局访问

    [Header("设置")]
    public GameObject soldierPrefab; // 士兵的预制体
    public float radius = 2.5f;        // 圆环半径
    public float heightOffset = -1f;  // 高度偏移

    [Header("材质颜色")]
    public Material humanMat;        // 玩家颜色 (蓝色)
    public Material aiMat;           // AI 颜色 (红色)
    public Material deadMat;         // 死亡颜色 (灰色/黑色)

    // 存储生成的士兵对象，Key是士兵ID
    private Dictionary<int, GameObject> soldierMap = new Dictionary<int, GameObject>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        
    }

    // 1. 生成圆环
    public void SpawnCircle(SoldierInfo[] soldiers)
    {
        foreach (var kvp in soldierMap) Destroy(kvp.Value);
        soldierMap.Clear();

        int count = soldiers.Length;
        float angleStep = 360f / count;
        Vector3 center = new Vector3(0, -20f, 0); // 定义圆心
        radius = Mathf.Max(radius, count * 0.25f); // 根据人数调整半径，保持间距

        for (int i = 0; i < count; i++)
        {
            SoldierInfo info = soldiers[i];
            float angle = info.id * angleStep * Mathf.Deg2Rad;
            Vector3 pos = center + new Vector3(Mathf.Cos(angle) * radius, heightOffset, Mathf.Sin(angle) * radius);

            GameObject soldier = Instantiate(soldierPrefab, pos, Quaternion.identity);
            soldier.name = $"Soldier_{info.id}";
            soldier.transform.LookAt(center);

            Renderer rend = soldier.GetComponent<Renderer>();
            rend.material = info.faction == "HUMAN" ? humanMat : aiMat;
            

            // 设置 3D Text
            TextMesh textMesh = soldier.GetComponentInChildren<TextMesh>();
            if (textMesh != null)
            {
                textMesh.text = $"ID: {info.id}\n密码: {info.pwd}";
            }

            soldierMap.Add(info.id, soldier);
        }
    }
// ==========================================
    // 1. 神迹降临：更新密码 + 播放光柱特效
    // ==========================================
    public void UpdateSoldierText(int id, int newPwd)
    {
        if (soldierMap.ContainsKey(id))
        {
            GameObject target = soldierMap[id];
            TextMesh textMesh = target.GetComponentInChildren<TextMesh>();
            if (textMesh != null)
            {
                textMesh.text = $"ID: {id}\n密码: {newPwd}";
            }
            
            // 触发神迹光柱特效
            StartCoroutine(SpawnLightPillar(target.transform.position, target.GetComponent<Renderer>().material));
        }
    }

    // 光柱动画协程
    IEnumerator SpawnLightPillar(Vector3 pos, Material mat)
    {
        // 动态创建一个圆柱体
        GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(pillar.GetComponent<Collider>()); // 移除碰撞体
        
        // 设置材质和初始位置 (从天上砸下来)
        pillar.GetComponent<Renderer>().material = mat;
        Vector3 startPos = pos + new Vector3(0, 15f, 0);
        Vector3 endPos = pos;
        
        float duration = 0.3f;
        float elapsed = 0f;

        // 砸落动画
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            pillar.transform.position = Vector3.Lerp(startPos, endPos, t);
            // 让光柱变得细长
            pillar.transform.localScale = new Vector3(0.5f, 10f, 0.5f); 
            yield return null;
        }

        // 停留瞬间后，迅速变细消失
        duration = 0.5f;
        elapsed = 0f;
        Vector3 startScale = pillar.transform.localScale;
        Vector3 endScale = new Vector3(0f, 10f, 0f);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            pillar.transform.localScale = Vector3.Lerp(startScale, endScale, elapsed / duration);
            yield return null;
        }

        Destroy(pillar); // 销毁光柱
    }

    // ==========================================
    // 2. 淘汰死亡：播放爆裂特效
    // ==========================================
    public void EliminateSoldier(int id)
    {
        if (soldierMap.ContainsKey(id))
        {
            GameObject target = soldierMap[id];
            Renderer rend = target.GetComponent<Renderer>();
            
            // 触发爆裂特效 (用原本的颜色炸开)
            ExplodeIntoCubes(target.transform.position, rend.material);

            rend.material = deadMat; // 变灰
            StartCoroutine(AnimateDeath(target));
        }
    }

    // 死亡爆裂方块特效
    void ExplodeIntoCubes(Vector3 pos, Material mat)
    {
        // 生成 15 个小方块
        for (int i = 0; i < 15; i++)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            // 随机在士兵周围散开一点
            cube.transform.position = pos + Random.insideUnitSphere * 0.5f; 
            cube.transform.localScale = Vector3.one * 0.3f; // 小方块大小
            cube.GetComponent<Renderer>().material = mat;

            // 添加物理刚体，使其受重力并被炸飞
            Rigidbody rb = cube.AddComponent<Rigidbody>();
            // 施加爆炸力 (力度, 爆炸中心点, 爆炸半径)
            rb.AddExplosionForce(500f, pos, 3f);

            // 2 秒后自动销毁碎片，防止卡顿
            Destroy(cube, 2f); 
        }
    }

    // 稍微修改原有的死亡动画协程 (让它倒下得更干脆)
    IEnumerator AnimateDeath(GameObject obj)
    {
        float duration = 0.5f;
        float elapsed = 0f;
        Vector3 startScale = obj.transform.localScale;
        Vector3 targetScale = startScale * 0.5f; // 缩小
        Quaternion startRot = obj.transform.rotation;
        Quaternion targetRot = startRot * Quaternion.Euler(90, 0, 0); // 倒地

        while (elapsed < duration)
        {
            if (obj == null) yield break;
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            obj.transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            obj.transform.rotation = Quaternion.Lerp(startRot, targetRot, t);

            yield return null;
        }
    }

    // ==========================================
    // 3. 重置清场
    // ==========================================
    public void ClearAll()
    {
        // 销毁字典中记录的所有士兵模型
        foreach (var kvp in soldierMap)
        {
            if (kvp.Value != null) 
            {
                Destroy(kvp.Value);
            }
        }
        soldierMap.Clear();

        // 可选：如果你觉得地上还有没炸完的小方块，可以通过标签清理
        // 但因为我们设置了 Destroy(cube, 2f)，它们两秒后会自动消失，不影响下一局
    }
}