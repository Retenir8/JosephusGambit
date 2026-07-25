using UnityEngine;
using UnityEngine.UI; // 必须引用 UI
using System.Linq;

public class UIManager : MonoBehaviour
{
    [Header("核心引用")]
    public GameClient gameClient; // 拖入挂载了 GameClient 的物体

    [Header("UI 面板分组")]
    public GameObject initPanel;
    public GameObject gamePanel;

    [Header("初始化面板")]
    public InputField inputTotalN;    // 输入总人数 n (比如 12)
    public InputField inputHumanPwds; // 输入你的密码列表，用逗号隔开 (比如: 5,12,3,8,9,1)
    public Button btnInitGame;        // 开始初始化按钮

    [Header("游戏控制面板")]
    public InputField inputID;    // 输入目标 ID
    public InputField inputPwd;   // 输入新密码
    public Button btnIntervene;   // 干预按钮
    public Button btnNext;        // 下一轮按钮
    public Button btnReset;       // 重置按钮
    public Text textStatus;       // 顶部状态栏
    public Text textLog;          // 底部滚动日志
    public ScrollRect scrollRect;

    [Header("退出游戏")]
    public Button btnQuit;


    void Start()
    {
        // 自动绑定按钮点击事件
        if (btnNext) btnNext.onClick.AddListener(OnNextClick);
        if (btnIntervene) btnIntervene.onClick.AddListener(OnInterveneClick);
        if (btnInitGame) btnInitGame.onClick.AddListener(OnInitClick);
        if (initPanel) initPanel.SetActive(true);
        if (gamePanel) gamePanel.SetActive(false);
        if (btnReset) btnReset.onClick.AddListener(OnResetClick);
        if (btnQuit) btnQuit.onClick.AddListener(OnQuitClick);
    }

    void OnResetClick()
    {
        // 切换 UI 面板
        SwitchToInitPanel();
        
        // 清空顶部日志文本
        UpdateStatus("游戏已重置，请重新部署阵型。");

        // 清理 3D 场景
        if (Visualizer.Instance != null)
        {
            Visualizer.Instance.ClearAll();
        }

        // 通知服务器重置
        if (gameClient != null)
        {
            gameClient.SendReset();
        }
    }

    // 切换回开局面板的辅助方法
    public void SwitchToInitPanel()
    {
        if (initPanel) initPanel.SetActive(true);
        if (gamePanel) gamePanel.SetActive(false);
    }
    public void SwitchToGamePanel()
    {
        if (initPanel) initPanel.SetActive(false);
        if (gamePanel) gamePanel.SetActive(true);
    }

    // 处理点击初始化按钮
    void OnInitClick()
    {
        string nStr = inputTotalN.text;
        string pwdsStr = inputHumanPwds.text;

        if (string.IsNullOrEmpty(nStr) || string.IsNullOrEmpty(pwdsStr))
        {
            UpdateStatus("<color=red>请输入总人数和初始密码！</color>");
            return;
        }

        if (int.TryParse(nStr, out int totalN))
        {
            // 总人数范围检查
            if (totalN < 2 || totalN > 30)
            {
                UpdateStatus("<color=red>总人数必须在 2 到 30 之间</color>");
                return;
            }

            try
            {
                // 将用户输入的 "5, 12, 3" 拆分成 int 数组
                int[] humanPwds = pwdsStr.Split(',')
                                         .Select(p => int.Parse(p.Trim()))
                                         .ToArray();

                // 检查每个密码数值范围
                foreach (int p in humanPwds)
                {
                    if (p < 1 || p > 40)
                    {
                        UpdateStatus("<color=red>密码必须在 1 到 40 之间</color>");
                        return;
                    }
                }

                // 简单的防呆校验：玩家需要输入的密码数量 = totalN 的一半（向上取整）
                int requiredPwds = (totalN + 1) / 2;
                if (humanPwds.Length < requiredPwds)
                {
                    UpdateStatus($"<color=red>警告: 你只输入了 {humanPwds.Length} 个密码，你需要为 {requiredPwds} 个士兵输入密码！</color>");
                    return;
                }
                else if (humanPwds.Length > requiredPwds)
                {
                    UpdateStatus($"<color=orange>提示: 你输入了 {humanPwds.Length} 个密码，但只需要 {requiredPwds} 个。多余的密码将被忽略。</color>");
                    return;
                }

                if (gameClient)
                {
                    gameClient.SendInitGame(totalN, humanPwds);
                    UpdateStatus("正在发送部署指令，等待 AI 回应...");
                }
            }
            catch
            {
                UpdateStatus("<color=red>密码格式错误！请使用英文逗号隔开数字，例如: 5,12,3</color>");
            }
        }
    }
    // 1. 下一轮
    void OnNextClick()
    {
        if (gameClient)
        {
            UpdateStatus("正在计算下一轮...");
            gameClient.SendNextRound();
            
        }
    }

    // 2. 发动神迹
    void OnInterveneClick()
    {
        string idStr = inputID.text;
        string pwdStr = inputPwd.text;

        if (string.IsNullOrEmpty(idStr) || string.IsNullOrEmpty(pwdStr))
        {
            UpdateStatus("<color=red>错误: 请输入完整的 ID 和 密码</color>");
            return;
        }

        if (int.TryParse(idStr, out int id) && int.TryParse(pwdStr, out int pwd))
        {
            // 确保数值落在允许范围
            if (id < 1 || id > 40 || pwd < 1 || pwd > 40)
            {
                UpdateStatus("<color=red>错误: ID 和 密码必须在 1 到 40 之间</color>");
                return;
            }

            if (gameClient)
            {
                gameClient.SendIntervention(id, pwd);
                UpdateStatus($"正在发送神迹: 将 {id}号 密码改为 {pwd}...");
            }
        }
        else
        {
            UpdateStatus("<color=red>错误: ID 和 密码必须是数字</color>");
        }
    }

    void OnQuitClick()
    {
        UpdateStatus("正在安全关闭系统...");

        // 告诉服务器：我们要关机了
        if (gameClient != null)
        {
            gameClient.SendQuit();
        }

        // 执行退出
        #if UNITY_EDITOR
            // 如果在 Unity 编辑器里运行，就停止播放
            UnityEditor.EditorApplication.isPlaying = false;
        #else
            // 如果是打包后的 exe，就直接退出程序
            Application.Quit();
        #endif
    }


    // --- 公共方法：供 GameClient 调用 ---
    
    // 更新顶部状态栏
    public void UpdateStatus(string msg)
    {
        if (textStatus) textStatus.text = msg;
        // 同时打印到 Log
        AppendLog(msg);
    }

    // 追加历史日志
    public void AppendLog(string msg)
    {
        if (textLog)
        {
            // 保持日志滚动到底部
            string current = textLog.text;
            textLog.text = current + "\n" + msg;
            scrollRect.verticalNormalizedPosition = 0f;
        }
    }
    // 清空历史记录
    public void ClearLog()
    {
        if (textLog) textLog.text = "";
        textLog.text = "history:\n"; 
    }
}