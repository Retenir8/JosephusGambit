from openai import OpenAI
import json
import os


DEEPSEEK_API_KEY = os.getenv("DEEPSEEK_API_KEY", "")

class AIBrain:
    def __init__(self):
        if DEEPSEEK_API_KEY == "":
            print("警告: 未配置 DeepSeek API Key，AI 将无法思考！")
            self.client = None
        else:
            self.client = OpenAI(
                api_key=DEEPSEEK_API_KEY,
                base_url="https://api.deepseek.com"
            )
            self.model_name = "deepseek-chat" 

    def generate_initial_passwords(self, ai_ids, n):
        """
        开局时，让 AI 为自己的士兵分配初始密码
        :param ai_ids: AI 士兵的 ID 列表 (例如 [2, 4, 6])
        :param n: 场上总人数
        """
        if not self.client:
            # 断网备用逻辑：随机生成
            import random
            return {str(id): random.randint(1, n) for id in ai_ids}

        system_prompt = """
        你正在玩“约瑟夫之弈”。游戏即将开始，场上总共有 n 个人。
        你需要为你的 AI 士兵分配初始密码（推荐 1 到 n 之间的整数）。
        为了增加存活率，密码的分布可以有大有小，体现战术性。
        
        【输出要求】
        必须严格输出 JSON，格式为键值对：{"士兵ID": 密码, ...}
        不要输出任何其他文本！
        """

        user_prompt = f"当前场上总人数 n={n}。请为以下 AI 士兵 ID 生成初始密码: {ai_ids}"

        try:
            response = self.client.chat.completions.create(
                model=self.model_name,
                messages=[
                    {"role": "system", "content": system_prompt},
                    {"role": "user", "content": user_prompt},
                ],
                response_format={'type': 'json_object'},
                temperature=1.0
            )
            content = response.choices[0].message.content
            if content.startswith("```json"):
                content = content.replace("```json", "").replace("```", "")
            
            # 返回字典，例如 { "2": 5, "4": 12, "6": 3 }
            return json.loads(content)
        except Exception as e:
            print(f"AI 生成初始密码失败: {e}")
            import random
            return {str(id): random.randint(1, n) for id in ai_ids}

    def think(self, game_state, next_victim_id):
        """
        调用 DeepSeek API 进行决策
        """
        if not self.client:
            return self.fallback_decision()

        # 1. 构建提示词
        system_prompt, user_prompt = self.construct_prompts(game_state, next_victim_id)

        try:
            # 2. 调用 API
            response = self.client.chat.completions.create(
                model=self.model_name,
                messages=[
                    {"role": "system", "content": system_prompt},
                    {"role": "user", "content": user_prompt},
                ],
                response_format={
                    'type': 'json_object'
                },
                temperature=2, # 稍微调高一点创造力，让嘲讽更骚
                stream=False
            )
            
            # 3. 解析结果
            content = response.choices[0].message.content
            if content.startswith("```json"):
                content = content.replace("```json", "").replace("```", "")
            
            result = json.loads(content)
            return result
            
        except Exception as e:
            print(f"DeepSeek 思考出错: {e}")
            return self.fallback_decision()

    def construct_prompts(self, game_state, next_victim_id):
        """构建 System 和 User Prompt"""
        
        # 提取幸存者信息
        survivors_desc = []
        for s in game_state['survivors']:
            faction = s['faction'] # 'AI' or 'HUMAN'
            survivors_desc.append(f"ID:{s['id']}({faction}, pwd:{s['pwd']})")
        
        survivors_str = ", ".join(survivors_desc)

        # System Prompt: 定义角色和输出格式
        system_prompt = """
        你正在玩一个名为“约瑟夫之弈”的生死游戏。你是 AI 阵营的指挥官。
        
        【游戏规则】
        1. 这是一个循环链表淘汰游戏。
        2. 你的目标是：保护 'AI' 阵营的士兵，尽可能淘汰 'HUMAN' 阵营。
        3. 你每局拥有2次“神迹干预”能力：可以修改场上任意一人的密码，从而改变报数轨迹。
        
        【输出要求】
        必须严格输出符合 JSON 格式的字符串，不要包含任何其他废话。格式如下：
        {
            "thought": "简短战术分析（30字以内）",
            "message": "对人类玩家说的一句挑衅或求饶的话（中文）",
            "intervene": true/false,
            "target_id": 目标ID (整数, 必须是活着的),
            "new_pwd": 新密码 (整数, 尽量为1到当前幸存者数量的两倍之间的整数)
        }
        """

        # User Prompt: 提供当前局势
        user_prompt = f"""
        【当前局势】
        - 场上幸存者: {survivors_str}
        - 按照当前规则，下一个将被淘汰的是: ID {next_victim_id}
        
        【请决策】
        如果死的是 ID {next_victim_id} 且他是 AI 阵营，你必须尝试干预！
        如果死的是 HUMAN，你可以选择嘲讽并袖手旁观，或者为了杀下一个敌人而调整密码。
        请输出 JSON。
        """
        
        return system_prompt, user_prompt

    def fallback_decision(self):
        """备用逻辑"""
        return {
            "thought": "连接 DeepSeek 失败...",
            "message": "我的思维电路正在重连...",
            "intervene": False,
            "target_id": 0,
            "new_pwd": 0
        }
