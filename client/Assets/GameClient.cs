using UnityEngine;
using System.Net.Sockets;
using System.Text;
using System.IO;
using UnityEngine.UI; // 如果你后面要用UI Text显示日志

[System.Serializable]
public class GameState
{
    public int n; //用于接收初始化的总人数
    public string status;
    public int eliminated_id;
    public string eliminated_faction;
    public int winner;
    public string winner_faction;
    public int next_m;
    public int[] survivors;
    public string ai_event;         // AI 的嘲讽/干预信息
    public string msg;              // 服务器返回的消息
    public bool success;            // 操作是否成功
    public SoldierInfo[] init_data; // 接收初始化数据
    public bool intervention;         // 是否触发了干预
    public int target_id;           // 接收被修改密码的士兵ID
    public int new_pwd;             // 接收新密码
}

[System.Serializable]
public class SoldierInfo
{
    public int id;
    public string faction;
    public int pwd;
}

public class GameClient : MonoBehaviour
{
    // --- 配置 ---
    public string serverIP = "127.0.0.1";
    public int serverPort = 5000;

    [Header("引用")]
    public UIManager uiManager;

    // --- 内部变量 ---
    private TcpClient client;
    private NetworkStream stream;
    private byte[] receiveBuffer = new byte[4096];


    [Header("Debug UI")]
    public Text logText; // 拖入一个 UI Text 来显示服务器消息

    void Start()
    {
        ConnectToServer();
    }

    void OnDestroy()
    {
        if (client != null) client.Close();
    }

    // 1. 连接服务器
    void ConnectToServer()
    {
        try
        {
            client = new TcpClient(serverIP, serverPort);
            stream = client.GetStream();
            Debug.Log("<color=green>成功连接到 Python 服务器!</color>");
            LogToUI("服务器已连接");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"连接失败: {e.Message}");
            LogToUI("连接失败，请检查 Python 是否运行");
        }
    }

    // 2. 每一帧检查是否有消息发来
    void Update()
    {
        if (stream != null && stream.DataAvailable)
        {
            int bytesRead = stream.Read(receiveBuffer, 0, receiveBuffer.Length);
            string data = Encoding.UTF8.GetString(receiveBuffer, 0, bytesRead);
            
            // 处理接收到的数据
            ProcessServerData(data);
        }
        
    }

    // 3. 处理服务器返回的 JSON
    void ProcessServerData(string json)
    {
        Debug.Log($"[Server]: {json}");
        try 
        {
            GameState state = JsonUtility.FromJson<GameState>(json);

            // A. 正常游戏进行中
            if (state.status == "PLAYING")
            {
                string info = $"淘汰: {state.eliminated_id}号 ({state.eliminated_faction}) 下轮报数={state.next_m}";
                
                // UI 显示状态
                if(uiManager) uiManager.UpdateStatus(info);
                Debug.Log(info);
                

                if (state.intervention && Visualizer.Instance != null)
                {
                    Visualizer.Instance.UpdateSoldierText(state.target_id, state.new_pwd);
                }
                
                // 3D 动画
                if (Visualizer.Instance) Visualizer.Instance.EliminateSoldier(state.eliminated_id);
                
                // 如果 AI 说话了
                if (!string.IsNullOrEmpty(state.ai_event) && uiManager)
                {
                    uiManager.UpdateStatus($"<color=orange>[AI]: {state.ai_event}</color>");
                }
            }
            // B. 神迹干预反馈
            else if (state.status == "INTERVENED")
            {
                string color = state.success ? "green" : "red";
                string log = $"<color={color}>神迹反馈: {state.msg}</color>";
                if(uiManager) uiManager.UpdateStatus(log);
                
                // 调用 Visualizer 更新 3D 密码文本
                if (state.intervention && Visualizer.Instance != null)
                {
                    Visualizer.Instance.UpdateSoldierText(state.target_id, state.new_pwd);
                }
            }
            // C. 游戏结束
            else if (state.status == "GAME_OVER")
            {
                string log;
                log = $"游戏结束！胜利者是: {state.winner}号 ({state.winner_faction})";
                 if(uiManager) uiManager.UpdateStatus(log);
                if (uiManager) uiManager.UpdateStatus(log);
            }
            // D. 初始化
            else if (state.status == "INIT_DONE")
            {
                if(uiManager) 
                {
                    uiManager.UpdateStatus(state.msg);
                    uiManager.SwitchToGamePanel(); // 部署成功瞬间切换UI面板
                }
                
                if (Visualizer.Instance != null && state.init_data != null)
                {
                    Visualizer.Instance.SpawnCircle(state.init_data);
                }
            }
            // E. 重置完成
            else if (state.status == "RESET_DONE")
            {
                if(uiManager) 
                {
                    uiManager.UpdateStatus(state.msg);
                    uiManager.ClearLog(); // 清空历史记录
                }
                Debug.Log("服务器端已重置");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"JSON 解析错误: {e.Message}");
        }
    }

    // --- 发送指令部分 ---

    public void SendInitGame(int totalN, int[] humanPwds)
    {
        // 将 int[] 转换为 JSON 数组字符串，例如 "[5, 12, 3]"
        string pwdsJson = "[" + string.Join(",", humanPwds) + "]";
        string json = $"{{\"action\": \"INIT\", \"n\": {totalN}, \"human_pwds\": {pwdsJson}}}";
        SendJson(json);
    }

    public void SendNextRound()
    {
        SendJson("{\"action\": \"NEXT_ROUND\"}");
    }

    public void SendIntervention(int targetId, int newPwd)
    {
        // 构建 JSON: {"action": "INTERVENE", "target_id": 1, "new_pwd": 50}
        string json = $"{{\"action\": \"INTERVENE\", \"target_id\": {targetId}, \"new_pwd\": {newPwd}}}";
        SendJson(json);
    }
    
    public void SendReset()
    {
        SendJson("{\"action\": \"RESET\"}");
    }

    private void SendJson(string jsonString)
    {
        if (client == null || !client.Connected) return;
        byte[] data = Encoding.UTF8.GetBytes(jsonString);
        stream.Write(data, 0, data.Length);
    }

    public void SendQuit()
    {
        SendJson("{\"action\": \"QUIT\"}");
        
        // 稍微等待 0.1 秒，确保这最后一条消息能成功发给服务器
        System.Threading.Thread.Sleep(100); 
        
        if (client != null) 
        {
            client.Close();
        }
    }
    
    // 简单的 UI 日志辅助
    void LogToUI(string msg)
    {
        if (logText != null) logText.text = msg;
    }
}