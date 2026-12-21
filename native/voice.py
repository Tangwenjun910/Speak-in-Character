"""Dune's short spoken vocabulary. Longest matching word wins, never rewrite a reading."""
from pathlib import Path
import re
from itertools import product
import idioms

LEX = {}
def words(tag, sound, synonyms):
    for word in synonyms.split():
        if word in LEX:
            raise ValueError('duplicate: '+word)
        LEX[word] = (tag, sound)

def group(tag, entries):
    for sound, sources in entries.items():
        words(tag, sound, sources)

# Names, numbers and unknown terms pass through. Keep compound pronouns intact.
for w in '我们 咱们 你们 他们 她们 自我 我国 我方 你方 忘我 他人 你我 你死我活 你追我赶 别人 别的 别处 不同 不仅 不管 非常规 不锈钢 不然 的确'.split():
    words('raw',w,w)
words('self','沙—丘','我 沙丘')
words('you','朋—友','你 您')
group('friend',{'朋—友':'朋友 伙伴 同伴 友人','好朋—友':'好朋友 好伙伴 挚友 好友'})
words('de','的','的')
words('time','今天','今天 今日')
group('time',{'明天':'明天 明日','昨天':'昨天 昨日','现在':'此刻 现在 眼下 目前','刚才':'刚才 方才 刚刚','晚上':'夜晚 晚上','等会':'待会儿 一会儿以后','以后':'以后 将来 今后'})
group('read',{'泥—嚎':'你好 您好','寺—特—特别':'特别','冰—冰冷':'冰冷','食—物':'食物','对不起':'抱歉 对不起','再—见':'再见 拜拜'})
words('need','需—需要','需要')
group('noun',{
 '吃的':'食品 食材 吃的东西 粮食 食品物资',
 '喝的':'饮料 饮品 喝的东西', '水':'饮用水 清水', '肉':'肉类', '饭':'饭菜 餐食',

 '这东西':'这个东西 这个物品 这个物体 这件物品','那东西':'那个东西 那个物体 那个物品',
 '人':'人员 人类','小家伙':'小家伙 小动物','家':'家里 住处 家园 住所',
 '外头':'外面 外边 外部 外面的天气','天':'天气 气候','脑袋':'头部 脑袋','肚子':'腹部',
 '路':'道路 路线 路途', '法子':'办法 方法 方案','事':'事情 事件 事儿','这事':'这件事情 这件事','那事':'那件事情 那件事',
 '力气':'体力 力气 力量', '声音':'声响 声音','伤':'伤势 伤口',
 '吃饭的地方':'餐厅 食堂 饭店','睡觉的地方':'卧室 睡觉的地方',
})
# A small set of feelings applies after different subjects, modifiers and negations.
group('state',{
 '饿':'饿 饥饿 肚子饿 肚子空空', '渴':'渴 口渴 嘴巴干',
 '困':'困 困倦 瞌睡 犯困', '累':'累 疲劳 疲惫 疲倦 劳累 筋疲力尽 疲乏',
 '冷':'冷 寒冷 发冷 冷飕飕', '热':'热 炎热 闷热 燥热 酷热', '暖暖':'暖和 温暖 暖洋洋',
 '怕':'怕 害怕 恐惧 恐慌 惊恐 畏惧','慌':'慌张 焦虑 紧张 不安',
 '伤心':'伤心 伤感 难过 悲伤 沮丧 失落 悲痛 伤心难过 心情不好',
 '开—心':'开心 开心极了 高兴 快乐 愉快 快活 欣喜 愉悦 开心快乐 心情很好',
 '气':'生气 愤怒 恼火 气愤 气恼','疼':'疼 疼痛 痛 痛疼','晕':'眩晕 头晕 头晕目眩',
 '难受':'难受 不舒服 身体不适','舒服':'舒服 舒适','饱':'吃饱 饱',
 '没力气':'没力气 无力 浑身无力 体力不支 精疲力竭','没劲':'没意思 无聊 乏味 枯燥',
 '好吃':'好吃 美味 可口 美味可口 好吃极了 味道不错 味道很好 味道好','好看':'好看 漂亮 美丽',
 '好':'不错 好棒 优秀 出色 美好','坏':'糟糕 糟糕透顶 恶劣','强':'强壮 强大 厉害',
 '重':'重 沉重 笨重','轻':'轻 轻盈','大':'大 巨大 庞大 硕大','小':'小 微小 娇小',
 '亮':'亮 明亮 耀眼','黑':'黑 黑暗 漆黑','吵':'吵 吵闹 嘈杂 喧闹','脏':'脏 肮脏',
 '远':'远 遥远','近':'近','慢':'慢 缓慢','快':'迅速 飞快 快速','多':'多 许多',
 '难':'难 困难 艰难 复杂','容易':'容易 简单','怪':'奇怪 古怪 陌生',
 '危险':'危险 凶险','安全':'安全','孤单':'孤独 寂寞 孤单',
})
group('feel',{'觉得':'认为 感觉到 感受到 感到 觉得 感觉 自己觉得'})
group('degree',{'很':'相当 特别地 好生 很是 很 挺 蛮','太':'太 太过 过于 实在太 实在是太','有点':'有一点点 有一点 有点 稍微 略微 略感 稍有','更':'更加 更为 更','最':'最为 最'})
group('neg',{'不':'不 并不','没':'没 没有 并没有 没有任何','不能':'不能 无法 不能够 没办法','还没':'还没有 尚未 还没','不再':'不再 再也不'})
words('cant','不懂','无法理解 不明白 不理解 搞不懂 听不懂 看不懂 不懂 弄不明白')
words('knowNot','不知道','不知道 不清楚 不晓得')
words('understand','懂','理解 明白 懂 知晓 了解')
words('message','意思','意思 说的意思')
words('ask','吗','吗')
words('done','了','了 啦')
words('brief','一下','一下 一下子 一小会儿 一会儿 一会 一下下 片刻')
words('help','帮','帮 帮助 协助 帮忙 帮帮 帮一下 帮一帮')
words('can','能','能 能够 可以')
words('want','想','想 想要 希望 打算 期望 渴望 准备要 希望能够')
words('must','要','要 得要 必须 一定要')
words('sleep','睡—睡觉','睡觉 睡眠 入睡 去睡觉 上床睡觉')
words('eat','吃','吃 进食 食用 吃点 吃一点 吃一些')
words('rest','歇歇','休息 歇一歇 休息休息 歇会儿 歇歇')
words('leave','走','离开 走开 走掉')
group('act',{
 '吃饭':'吃饭 用餐 就餐','喝—喝水':'喝水 喝点水 喝一点水 补充水分 饮水', '喝':'喝 饮用',
 '睡':'睡','回家':'回家 回到家里 回到家 返回家中',
 '干活':'工作 劳动 干活','拿':'搬运 携带 拿起 拿着 搬 带着 提起 取出 获取 拿走 获得 得到',
 '给':'给予 交给 递给 提供 赠送 送给','找':'寻找 搜寻 查找 找寻', '找到':'找到',
 '看':'观看 查看 观察 看看','看见':'看见 看到 发现 见到','听':'听 听听 倾听 聆听',
 '说':'说 讲述 表达 发言','告诉':'告诉 告知 通知','问':'询问 提问 问',
 '等':'等待 等候','回去':'回去 返回 回到原地','来':'过来 到来 前来','去':'前往 去往 去',
 '跑':'奔跑 跑步','跑掉':'逃跑 逃离','走路':'行走 走路 步行','跟着':'跟随 跟着',
 '玩':'玩 玩耍 玩一玩','玩游戏':'玩游戏 打游戏',
 '陪':'陪伴 陪','抱抱':'拥抱 抱一抱 抱抱','想':'想念 思念',
 '护着':'保护 守护 照顾','救':'救助 营救 拯救','咬':'撕咬 咬','挖':'挖掘 挖',
 '打':'攻击 殴打','弄坏':'破坏 损坏','修':'修理 修复 维修','做':'制作 做',
 '用':'使用 利用 运用','买':'购买 买','换':'交换 更换 换','洗':'清洗 洗',
 '试试':'尝试 试一试','停':'停止 停下','接着':'继续 接着','开始':'开始 开始进行',
 '想想':'考虑 思考 想一想','学':'学习 学','记住':'记住 记得','忘了':'忘记 遗忘',
 '知道':'知道','认识':'认识 结识','担心':'担心 担忧','不喜—欢':'讨厌 厌恶',
})
words('like','喜—欢','喜欢 喜爱 钟爱')
words('mood','心情','心情')
words('noHappy','不开—心','不开心')
words('good','好','好')
words('strong','好','非常 十分 极其 格外 极度 非常的')
words('cause','因为','因为 由于')
words('then','就','所以 因此 于是 因而 然后 接下来 所以说')
words('but','可是','但是 然而 可是 不过')
group('simple',{
 '为—什么':'为什么 为何 什么原因','哪':'哪里 哪儿 何处 什么地方','啥':'什么 什么东西',
 '咋办':'应该怎么办 怎么办 该怎么办 怎么办才好','怎么':'怎么样 如何',
 '咋了':'怎么了 发生了什么 怎么回事','这样':'这样 这个样子 这样的事情 发生这样的事情',
 '那样':'那样 那个样子',
 '再':'再次 再一次 重新','就':'就','马上':'马上 立刻 立即',
 '先':'首先 先','还':'依然 仍然','也':'同样也 也','好像':'似乎 好像 貌似',
 '可能':'可能 也许 大概 或许','肯定':'一定 肯定','真的':'真的 确实',
 '够了':'足够了 已经够了','够':'足够 充足','少':'少量 少许','一点':'一点点 一点 一些',
 '好多人':'许多人 很多人','行吗':'可以吗 行不行 好不好 好吗','没事':'没关系 不要紧 没事',
})

words('place','这儿','这里 此处 这个地方 这个位置')
words('place','那儿','那里 那个地方 那边')
words('together','一起','一起 一块儿 一同 共同')
words('should','得','应该 应当 理应')
words('join','做','成为')
words('willing','想','愿意 乐意')
words('weak','不太','不太 不是很 不怎么')
words('look','好像','看起来好像 看上去好像 看上去 看起来')
words('body','肚子','肚子')
words('friendNew','新朋—友','新朋友 新伙伴 新同伴')
words('made','有','交到了 交到 结交')
words('one','一个','一个 一位')
words('thing','东西','东西 物品 物件 物体 物资 行李 货物 道具')
words('no','不要','不要')
words('stop','别','别 千万不要 请不要')
words('qcan','能不能','可不可以 能不能 是否可以 是否能够 能否 可否')
words('tell','说啥','说什么 在说什么 在讲什么 说的是什么')
words('invite','请','请')
words('with','跟','跟 与 和')
words('look','朋—友好像','你好像')
words('greet','朋—友~还好吗','你好吗')
words('stuff','吃|吃的','吃东西 吃点东西 吃些东西 吃一点东西 吃一些东西')
words('thanks','懈—谢','谢谢 感谢 多谢 非常感谢 真的非常感谢 特别感谢 十分感谢')
words('askYou','请朋—友','请你 麻烦你')
words('health','身体','身体')
words('how','还好吗','感觉怎么样 感觉如何 身体好吗 身体怎么样 身体如何')
words('friendly','做朋—友','做朋友 成为朋友 交朋友')
words('change','变','变成 变为 变得')
words('soon','快点','尽快 赶快 赶紧')
words('plan','能','应该可以')
words('there','在哪','在哪 在哪儿 在哪里 在什么地方')
words('strange','咋','怎么 怎么样了')
# Protect common compounds which contain a pronoun or a different sense of a verb.
for w in '说不定 不能不 舍不得 不愿意 非常时期 有意思 重要 大家 小心 大部分 生日快乐 计算机 手机 电脑 软件 程序 游戏 空间站 星空龙 休息室 不一定 不得不 请求 不得了'.split():
    if w not in LEX: words('raw',w,w)

# A phrase matches grammatical roles, not a memorized sentence. A numbered slot
# copies a word. | separates groups and ~ marks a longer hesitation.
RULES=[]
def rule(pattern,output):
    for tags in product(*(part.split('/') for part in pattern.split())):
        if any(ch.isdigit() and int(ch)>len(tags) for ch in output):
            raise ValueError(pattern)
        RULES.append((tags,output))

idioms.install(LEX,words,rule)
PROTECTED = idioms.protected_terms(LEX)

# Qualifiers before a state can disappear, but a negation before a feeling
# takes priority, e.g. not feeling cold is different from feeling cold.
rule('thanks you de help','1|2帮沙—丘')
rule('thanks self de help','1|2帮朋—友')
rule('thanks you/self','1|2')
rule('askYou','1|')
rule('you/self de health time','1~4|')
rule('you/self de health how','1~4')
rule('you/self de how','1~3')
rule('want/willing with you friendly','12你|4')
rule('want/willing with self friendly','123|4')
rule('feel time noun','2|3|')
rule('neg feel degree state','1234')
rule('neg feel state','123')
rule('feel neg degree state','234')
rule('feel neg state','23')
rule('feel degree state done','23|')
rule('feel degree state','23')
rule('feel state done','2|')
rule('feel state','2')
rule('feel noun/thing/place','2|')
rule('look weak state','1|23')
rule('neg degree state','123')
rule('neg state','12')
rule('neg feel','12')
rule('degree state done','12|')
rule('degree state','12')
rule('state done','1|')
rule('time de','12')
rule('time','1|')
rule('self no','1~2')
rule('self/you de message','1说啥')
rule('self/you de','12')
rule('self/you tell','1说啥')
rule('self/you','1~')
rule('place/noun/thing/body degree state done','1|23|')
rule('place/noun/thing/body degree state','1|23')
rule('place/noun/thing/body state','1|2')
rule('cant/knowNot/understand','1~')
rule('request help self/you/friend','23|')
rule('request','')
rule('can help self/you/friend','123|')
rule('help self/you/friend','12|')
rule('help brief','帮帮')
rule('can rest brief','12')
rule('rest brief','1')
rule('no/stop leave self/you','别丢下3')
rule('no act/rest/eat/leave/help','别2')
rule('no want/must sleep','123')
rule('leave self/you','离开2')
rule('leave place','从2走')
rule('eat thing','吃|吃的')
rule('then/cause','~')
rule('but','~可是|')
rule('check','~行吗')
rule('want rest brief','1|2')
rule('neg/weak want/must sleep','123')
rule('want/must sleep','2~要—要')
rule('want/willing with you/self','123|')
rule('together act','12')
rule('made one friendNew/friend','有3啦')
rule('made friendNew/friend','有2啦')
rule('mood weak good','心里|不太好')

# The native renderer and the trial app use the same token boundaries.
GAPS={}
def gaps(left,right,mark):
    for a,b in product(left.split(),right.split()):
        GAPS[a,b]=mark
gaps('state noHappy done','self you want must should rest neg can feel time','~')
gaps('want must','act eat stuff rest leave','|')
gaps('like','self you friend friendNew','|')
gaps('need','self you friend noun thing read raw','|')
gaps('act','thing','|')
gaps('read','read','|')
gaps('de','friend friendNew','|')

def normalize(tokens):
    # Suppress a repeated subject only across a connector followed by a desire.
    # "I am tired so I want..." becomes two chunks sharing a subject.
    if tokens and tokens[-1][0]=='ask':
        for j,token in enumerate(tokens[:2]):
            if token[0]=='can' and (not j or tokens[0][0] in ('self','you')) and j+2<len(tokens):
                tokens[j]=('request','')
                tokens[-1]=('check','')
                break
    for i,(tag,text) in enumerate(tokens):
        if tag=='strong':
            next_word=tokens[i+1][1] if i+1<len(tokens) else ''
            tokens[i]=('degree','很' if next_word.startswith('好') else '好')
    subject=''
    result=[]
    for i,(tag,text) in enumerate(tokens):
        if tag in ('self','you','friend'):
            if i and tokens[i-1][0]=='then' and tag==subject and i+1<len(tokens) and tokens[i+1][0] in ('want','must'):
                continue
            subject=tag if tag in ('self','you') else ''
        result.append((tag,text))
    return result

def tokenise(s):
    i=0
    while i<len(s):
        for size in range(min(8,len(s)-i),0,-1):
            word=s[i:i+size]
            if size==4 and word in PROTECTED:
                yield 'raw',word
                i+=size
                break
            if word in LEX:
                yield LEX[word]
                i+=size
                break
        else:
            yield 'raw',s[i]
            i+=1

def pronounce(s):
    tokens=normalize(list(tokenise(s)))
    tags=tuple(t for t,_ in tokens)
    out=[]
    i=0
    while i<len(tags):
        if i:
            out.append(GAPS.get((tags[i-1],tags[i]),''))
        for key,template in RULES:
            if tags[i:i+len(key)]==key:
                out.extend(tokens[i+int(c)-1][1] if c.isdigit() else c for c in template)
                i+=len(key)
                break
        else:
            out.append(tokens[i][1])
            i+=1
    body=''.join(out).strip('|~')
    return re.sub(r'[|~]+',lambda m:'...' if '~' in m[0] else ' ',body) or s


def emit():
    """Build read-only tables. Neither a Python process nor user data is needed by the IME."""
    tags = sorted({tag for tag,_ in LEX.values()} | {'request','check'})
    rows = ['// Generated by voice.py. Edit the vocabulary and grammar there.',
            'enum class Tag : unsigned char {' + ','.join('k'+tag for tag in tags) + '};',
            'struct Gap { Tag left,right; wchar_t mark; };',
            'static constexpr Gap gaps[]={']
    for (a,b),mark in sorted(GAPS.items()):
        rows.append(f"{{Tag::k{a},Tag::k{b},L'{mark}'}},")
    rows.extend(['};',
            'struct Word {const wchar_t* key; Tag tag; const wchar_t* sound;};',
            'static constexpr Word words[]={'])
    for word,(tag,sound) in sorted(LEX.items(),key=lambda a:(a[0][0],-len(a[0]),a[0])):
        if not re.fullmatch('[一-鿿]{1,8}',word) or not re.fullmatch('[一-鿿—|~？]{1,12}',sound):
            raise ValueError(word)
        rows.append(f'{{L"{word}",Tag::k{tag},L"{sound}"}},')
    rows.extend(['};','struct Rule {int length; Tag types[4]; const wchar_t* format;};',
                 'static constexpr Rule rules[]={'])
    used=set()
    for key,form in RULES:
        if key in used or len(key)>4 or not re.fullmatch('[一-鿿—|~1-4]*',form):
            raise ValueError(key)
        used.add(key)
        rows.append('{'+str(len(key))+',{'+','.join('Tag::k'+tag for tag in key)+'},L"'+form+'"},')
    rows.append('};')
    rows.append('static constexpr unsigned long long protectedKeys[]={')
    for word in sorted(PROTECTED):
        rows.append('0x'+word.encode('utf-16-be').hex()+'ULL,')
    rows.append('};')
    path=Path(__file__).with_name('voice.inc')
    data=('\n'.join(rows)+'\n').encode('utf8')
    if not path.exists() or path.read_bytes()!=data:
        path.write_bytes(data)

if __name__=='__main__':
    emit()
