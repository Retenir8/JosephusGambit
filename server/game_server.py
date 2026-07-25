import socket
import json
import random
import time
from ai_brain import AIBrain

# ===========================
# 1. 核心数据结构：约瑟夫节点
# ===========================
class Soldier:
    def __init__(self, id, faction, password):
        self.id = id
        self.faction = faction  # 'HUMAN' or 'AI'
        self.password = password
        self.next = None

    def to_dict(self):
        return {"id": self.id, "faction": self.faction, "pwd": self.password}

# ===========================
# 2. 游戏逻辑引擎
# ===========================
class JosephusGame:
    def __init__(self, total_soldiers=12):
        self.total = total_soldiers
        self.head = None
        self.current_m = 20  # 初始 m 值，题目设定
        self.survivors = []
        self.current_node = None  # 当前节点
        self.intervention_count = {"HUMAN": 2, "AI": 2} # 神迹干预次数
        

    def init_game(self, total_soldiers, human_pwds_dict, ai_pwds_dict):
        """完全自定义的初始化"""
        self.total = total_soldiers
        self.head = None
        self.survivors = []
        self.intervention_count = {"HUMAN": 2, "AI": 2}
        prev = None
        
        print(f"--- 游戏初始化: 共 {self.total} 人 ---")
        
        for i in range(1, self.total + 1):
            faction = 'AI' if i % 2 == 0 else 'HUMAN'
            
            # 从传入的字典中获取密码，如果没有则默认给 5
            if faction == 'HUMAN':
                pwd = human_pwds_dict.get(i, 5) 
            else:
                pwd = ai_pwds_dict.get(str(i), 5) # JSON 解析出来的 key 通常是字符串
                
            new_node = Soldier(i, faction, int(pwd))
            self.survivors.append(i)
            
            if self.head is None:
                self.head = new_node
            else:
                prev.next = new_node
            prev = new_node
            print(f"生成士兵 -> ID:{i}, 阵营:{faction}, 密码:{pwd}")
        
        prev.next = self.head 
        self.current_node = self.head 
        self.current_m = 20 # 题目默认初始上限为 20

    def intervene(self, faction, target_id, new_pwd):
        """神迹干预：修改特定士兵的密码"""
        if self.intervention_count[faction] <= 0:
            return False, "干预次数已用完"
        
        temp = self.head
        for _ in range(self.total): # 遍历寻找
            if temp.id == target_id:
                temp.password = new_pwd
                self.intervention_count[faction] -= 1
                return True, f"{faction} 将士兵 {target_id} 密码修改为 {new_pwd}"
            temp = temp.next
        return False, "未找到目标士兵"

    def play_round(self):
        """执行一轮约瑟夫淘汰"""
        if len(self.survivors) <= 1:
            return {"status": "GAME_OVER", "winner": self.survivors[0], "winner_faction": "AI" if self.survivors[0] % 2 == 0 else "HUMAN"}

        # 报数逻辑：我们需要找到第 m-1 个节点（前驱节点），以便删除第 m 个
        # 模拟报数过程
        prev = None
        curr = self.current_node
        
        # 报数 1 到 m
        # 实际移动步数为 m-1 (因为当前节点算报数1)
        # 为了演示，我们简单移动 m-1 次
        for _ in range(self.current_m - 1):
            prev = curr
            curr = curr.next

        # 此时 curr 是要出列的人
        eliminated_soldier = curr
        
        # --- 核心规则：死者的密码成为下一轮的 m ---
        next_m_value = eliminated_soldier.password
        
        # 执行删除
        # 如果是头节点被删，需要特殊处理（虽然循环链表中头节点只是个标记）
        # 这里为了简单，我们用“真正”的链表删除逻辑：
        # 找到 pre 节点。由于是单向链表，上面的循环其实已经找到了 prev
        # 但如果是 m=1 的情况，我们需要遍历一圈找到 prev
        if self.current_m == 1:
            temp = self.current_node
            while temp.next != self.current_node:
                temp = temp.next
            prev = temp
            
        # 删除操作
        prev.next = curr.next
        self.current_node = curr.next # 下一轮从出列者的下一个人开始
        self.current_m = next_m_value # 更新 m
        
        # 更新存活列表
        if eliminated_soldier.id in self.survivors:
            self.survivors.remove(eliminated_soldier.id)
            
        return {
            "status": "PLAYING",
            "eliminated_id": eliminated_soldier.id,
            "eliminated_faction": eliminated_soldier.faction,
            "next_m": next_m_value,
            "survivors": self.survivors
        }
    
    def get_all_survivors(self):
        """辅助方法：获取所有存活节点的列表"""
        nodes = []
        if not self.head: return nodes
        
        curr = self.head
        for _ in range(self.total): # 遍历一圈（注意处理死循环）
            if curr.id in self.survivors:
                nodes.append(curr)
            curr = curr.next
            if curr == self.head: break
        # 简单版：
        return [self.find_soldier(sid) for sid in self.survivors]

    def find_soldier(self, id):
        """辅助方法：根据 ID 找节点"""
        curr = self.head
        if not curr: return None
        while True:
            if curr.id == id: return curr
            curr = curr.next
            if curr == self.head: break
        return None

    def preview_next_victim(self):
        """预演：计算在当前 m 值下，谁会出列"""
        # 逻辑同 play_round，但不删除节点
        curr = self.current_node
        # 移动 m-1 步
        for _ in range(self.current_m - 1):
            curr = curr.next
        return curr

# ===========================
# 3. 网络通信层
# ===========================
def start_server():
    game = JosephusGame(12)
    ai_brain = AIBrain()
    server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server.bind(('127.0.0.1', 5000)) # 监听本地 5000 端口
    server.listen(1)
    
    print("约瑟夫之弈服务器启动")
    
    conn, addr = server.accept()
    print(f">>> Unity 已连接: {addr}")
    
    try:
        while True:
            data = conn.recv(1024).decode('utf-8')
            if not data:
                break
            
            # 模拟粘包处理
            print(f"收到指令: {data}")
            request = json.loads(data)
            response = {}

            if request['action'] == 'INIT':
                n = request.get('n', 12)
                human_pwds_list = request.get('human_pwds', [])
                
                # 奇数是玩家，偶数是 AI
                human_ids = [i for i in range(1, n + 1) if i % 2 != 0]
                ai_ids = [i for i in range(1, n + 1) if i % 2 == 0]
                
                # 组装玩家密码字典 (按照输入的顺序赋给奇数 ID)
                human_pwds_dict = {}
                for i, hid in enumerate(human_ids):
                    # 如果玩家输入的密码不够，默认给 5
                    human_pwds_dict[hid] = human_pwds_list[i] if i < len(human_pwds_list) else 5
                
                print(">>> 正在请求 AI 部署防线密码...")
                ai_pwds_dict = ai_brain.generate_initial_passwords(ai_ids, n)
                
                # 初始化游戏
                game.init_game(n, human_pwds_dict, ai_pwds_dict)
                init_data = []
                curr = game.head
                for _ in range(n):
                    init_data.append({"id": curr.id, "faction": curr.faction, "pwd": curr.password})
                    curr = curr.next
                    
                response = {
                    "status": "INIT_DONE", 
                    "n": n, 
                    "msg": "游戏初始化完成，AI 已部署完毕！",
                    "init_data": init_data 
                }


            if request['action'] == 'NEXT_ROUND':
                # ---------------- AI 决策阶段 ----------------
                # 1. 预演：谁是下一个倒霉蛋？
                next_victim = game.preview_next_victim()
                
                # 2. 收集当前状态给 AI
                current_state = {
                    "survivors": [s.to_dict() for s in game.get_all_survivors()]
                }
                
                # 3. AI 思考 (如果 AI 还有干预次数)
                ai_response = {}
                if game.intervention_count['AI'] > 0:
                    print(">>> AI 正在思考")
                    decision = ai_brain.think(current_state, next_victim.id)
                    
                    # 4. 执行 AI 决策
                    ai_msg = decision.get('message', '...')
                    if decision.get('intervene'):
                        target = decision.get('target_id')
                        pwd = decision.get('new_pwd')
                        # 执行干预
                        success, log = game.intervene("AI", target, pwd)
                        if success:
                            ai_response['ai_event'] = f"{ai_msg} (AI 将 {target}号 密码改为 {pwd})"
                            ai_response['intervention'] = True
                            ai_response['target_id'] = target
                            ai_response['new_pwd'] = pwd
                        else:
                            ai_response['ai_event'] = f"{ai_msg} (AI 干预失败)"
                        
                    else:
                        # 仅嘲讽，不干预
                        ai_response['ai_event'] = ai_msg
                else:
                    ai_response['ai_event'] = "AI 能量耗尽，无法干预。"

                result = game.play_round()
                # 合并 AI 的消息到返回结果中
                response.update(result)
                if 'ai_event' in ai_response:
                    print(f">>> AI 决策: {ai_response['ai_event']}")
                    response['ai_event'] = ai_response['ai_event']
                    if ai_response.get('intervention'):
                        response['intervention'] = True
                        response['target_id'] = ai_response.get('target_id')
                        response['new_pwd'] = ai_response.get('new_pwd')

            elif request['action'] == 'INTERVENE':
                target_id = request['target_id']
                new_pwd = request['new_pwd']
                success, msg = game.intervene("HUMAN", target_id, new_pwd) # 如果是玩家干预
                response = {
                    "status": "INTERVENED", 
                    "msg": msg, 
                    "success": success,
                    "intervention": True, # 告诉前端是否成功干预
                    "target_id": target_id, # 告诉前端改了谁
                    "new_pwd": new_pwd      # 告诉前端新密码是多少
                }

            elif request['action'] == 'RESET':
                # 接收到重置指令，清空当前游戏状态并回复前端
                game = JosephusGame(12)  # 创建新游戏实例，清除原来的所有节点
                response = {"status": "RESET_DONE", "msg": "输入士兵总数并布置你的士兵密码"}

            elif request['action'] == 'QUIT':
                print(">>> 收到客户端退出指令，正在安全关闭服务器")
                response = {"status": "QUITTING", "msg": "再见！"}
                conn.sendall(json.dumps(response).encode('utf-8'))
                break # 跳出 while True 循环，程序将执行 finally 里的 close 并结束运行

            # 发送回 Unity
            conn.sendall(json.dumps(response).encode('utf-8'))
            
    except Exception as e:
        print(f"发生错误: {e}")
    finally:
        conn.close()

if __name__ == "__main__":
    start_server()