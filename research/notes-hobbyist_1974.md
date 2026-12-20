# 考据笔记：1974 年的爱好者（topic = hobbyist_1974）

事实文件：`research/facts-hobbyist_1974.json`。事实 id 用 **F-201 到 F-290** 这一段（见下面第 0.3 条的决定）。
检索和抓取合计 41 次（上限 45），明细在第 9 节。

## 0. 读之前要知道的三件事

### 0.1 原始出处比线索里的二手页更有用

这次最有价值的两个出处不在给定的线索里，都是 1974 年当时的印刷品：

- **《Radio-Electronics》1974 年 7 月号**（Mark-8 文章所在的那一期）的扫描件，worldradiohistory.com：
  <https://www.worldradiohistory.com/Archive-Radio-Electronics/70s/1974/Radio-Electronics-1974-07.pdf>。
  用 webReader 能直接取到全本的 OCR 文本（curl 被 403 拒绝）。8008 的 120 美元、板子的 47.50 美元、5 美元的资料包、处理品市场的电源、同一期里的邮购广告，都从这里逐句抄的。
- **Amateur Computer Society（ACS）通讯 1966–1976 全套**的扫描件，Computer History Museum 档案：
  <https://archive.computerhistory.org/resources/access/text/2012/03/102654910-05-01-acc.pdf>（245 页，带 OCR 文本层）。
  已用 curl 下载到 `research/downloads/hobbyist_1974/acs_newsletters.pdf`，并用 `pdftotext -layout` 转成 `research/downloads/hobbyist_1974/acs_newsletters.txt`（下文给的行号都指这个 txt）。
  ACS 是 1974 年时美国唯一的电脑爱好者通讯组织（Homebrew 要到 1975 年 3 月才成立），它的通讯里有 1974 年 6 月对 Mark-8 的报道、8008 的实际行情价、会员之间的零件转让、去哪里买便宜器材。

### 0.2 OCR 摘句怎么写

这两个扫描件只有 OCR 文本层，错误很多（`oan` = can，`1s` = is，`maohine` = machine）。做法：

- JSON 里的 `quote` **照 OCR 原样抄**，复核员用 pdftotext 或 webReader 取到的是同一串字符，能检索到。
- 通顺的读法写在 `note` 里，并给出 PDF 页码和 txt 行号。
- Radio-Electronics 那份的 OCR 把连字符两边加了空格（`Mark -8`、`ship- ping`），`quote` 里保留。
- 维基条目里斜体和脚注标记（`_Byte_`、`[28]`）不算原文：斜体照平文本写，脚注标记夹在句子中间的（F-208、F-213）拆成两段摘句。
- ACS 通讯有的句子从一栏末尾接到下一栏开头，或者跨页（F-229、F-232、F-241、F-280），这类也拆成两段各自连续的摘句，`note` 里写明。

### 0.3 我自己定的三件事（brief 第 0 节的默认处理）

1. **事实 id 分段。** `docs/json-schemas.md` 只规定了 `F-` 加三位数字，没规定三份主题文件怎么分段。合并规则是"id 保持不变"，三份文件都从 F-001 起编就会撞号。本主题在三份里排第三，我用 **F-201 起**。另两份如果也用了 2xx 段，合并时要改号。
2. **四舍五入不算两种说法。** 原刊写板子一套 47.50 美元含运费，Wikipedia 和 Titus 本人的回忆都取整说 50 美元：事实按原刊写，`note` 里记下取整的说法，不标 disputed。真正互相矛盾的（资料包销量）才标 disputed。
3. **年份早于 1974 的同期材料照收，但在陈述里写明年份。** 1974 年当年二手电传的价格没有查到，只能拿 1966、1969、1970、1972 年 ACS 通讯里的价格做参照，每条都标了年份，编剧不要当成 1974 年的价格用。

## 1. 问题 1：1974 年的爱好者怎样得到电传打字机

### 结论

- **机器是什么。** Model 33 有三种：ASR（带键盘、打印、八单位纸带阅读器和穿孔器）、KSR（只有键盘和打印）、RO（只打印）。110 波特，七位 ASCII 加一位偶校验、两位停止位，只有大写。到 1975 年产量超过 50 万台。事实 F-201、F-202、F-208、F-209。
- **为什么到处都是它。** 1963 年 AT&T 的 TWX 网络改用 Model 33（110 波特、无小写的 ASCII 子集），所以美国办公场所里到处是这机器。F-213。
- **纸带阅读器和穿孔器怎么用。** 阅读器在机身左前方，一根 START/STOP/FREE 三位拨杆；穿孔器紧挨在阅读器后面，必须用涂油的纸带；阅读器靠金属探针机械探测孔；阅读器和穿孔器**不能各自独立使用**，都挂在键盘和打印机构上；两者都能处理八位数据，可以用来向计算机载入或导出二进制程序。F-203 到 F-207。
- **价格：只有参照点，没有 1974 年的二手成交价。** 新机 1963 年约 1000 美元（F-210），1976 年新的只打字的 RO 约 600 美元（F-211），1975 年 8 月 MITS 的价目表里 ASR 是 1500 美元（F-212）。爱好者手里的是二手和处理品：1972 年一位 ACS 会员的 ASR-33 约占他整个自制电脑项目成本的 40%（F-214，推算约 800 美元）；1969 年 Model 28 ASR 的"商业处理品价格"1300 美元起（F-216）。
- **渠道。** 1966 年 ACS 通讯就有"哪里买二手 Teletype 器材"一栏（F-217）；1970 年通讯上有人求购"能修好的 ASR-33 或 KSR-33"（F-215）；1974 年有会员说业余无线电大会是便宜器材的好来源，50 美元买到一台完好的 IBM I/O 打字机（F-218）。Terry Ritter 接的是一台他认为是 1930 年代的老机器，接口自己做（F-221）。
- **买不起电传的替代办法。** 1974 年 4 月号 Popular Electronics 上 Don Lancaster 的 ASCII 键盘，套件 39.50 美元，文中说加个并串转换器"等于半台 ASR-33"（F-219）。Mark-8 文章本身只说输出锁存模块可以接"例如电传"（F-224）。1974 年 7 月《Electronics》说用移位寄存器接电传，元件只要约 6.50 美元（F-220）。到 1974 年底有 175 美元的视频终端套件（F-222），1975 年 ADM-3 这类哑终端开始挤压电传（F-223）。
- Mark-8 的输出设备在文章里的定位是 ASCII 键盘或 TV Typewriter（见 F-238 的同页目录和 F-224），电传是"可以接"的外设之一，不是默认配置。

### 没查清的

- **1974 年二手 ASR-33、KSR-33 的典型价格。** 三次检索都没有找到带年份的同期出处的成交价。检索摘要里出现过三个数字，我都没打开核对，**没有写进事实**：Datamation 1977 年 7 月号的二手 ASR-33 875 美元；Kilobaud 1981 年 2 月号的二手 KSR-33 185 美元；Hackaday 一篇回顾文章下读者评论说的月租 20 美元。
- **租赁。** 打开了 Wikipedia 的 Telex / TWX 条目，只讲网络史，没有讲终端是租是卖。ACS 通讯 1966–1976 全文按 rent / lease / rental / leasing 检索，零命中。
- **学校处理品。** 没有找到学校或大学把电传处理给爱好者的同期记载。ACS 通讯里离得最近的是 1970 年 7 月纽约的一场旧电脑拍卖（五台 LGP-30 连 Flexowriter 卖 300 到 550 美元一台），我看了原文但没写成事实，因为它卖的不是电传，也不是学校。

## 2. 问题 2：买元件的渠道，以及 8008 的价格

### 结论

- **8008 的零售价是 120 美元。** Mark-8 文章自己写的："向 Intel 买，120.00 美元"（F-225）；Wikipedia 说 1972 年 4 月进目录时定价 120 美元（F-226）。
- **但爱好者实际不付 120。** 两个月后 ACS 通讯就说"在别处 50 美元左右就能买到"（F-227），并转述 1973 年 Bill Godbout Electronics（加州）的邮购广告价 50 美元（F-228）；到 1975 年 3 月，会员之间转让价是 40 美元（F-229）。对照：8080 在 1974 年 4 月推出时单片 360 美元（F-230）。
- **一本 Mark-8 要多少钱。** 设计者对 ACS 说最小的 256 字节配置"大约 300 美元"（F-232）；六块板子一套 47.50 美元含运费，新泽西州 Englewood 的 Techniques Inc. 供应，上市时只有 100 套现货，卖完要等 6 到 8 周（F-233、F-234）；52 页资料包 5 美元加邮费，第一类邮件合计 5.50 美元（F-235）；1101 存储芯片批量约 1.80 美元一片（F-231）。
- **邮购广告。** 同一期 Radio-Electronics 里有 Poly Paks（马萨诸塞州 Lynnfield）的零件广告，列 7400 系列 TTL 单价、可以电话订 C.O.D.（F-237）；Southwest Technical Products 的 ASCII 键盘编码器套件 39.95 美元含邮费（F-238）；Edmund Scientific 的目录广告自称有"许多难得的处理品特价"（F-239）。
- **处理品。** Mark-8 文章直接说"处理品市场上有很多合用的好电源"（F-236）。ACS 通讯 1974 年 6 月号介绍巴尔的摩一家周六对公众开放的器材店（F-240）。Ritter 的回忆里，他的元件都是 surplus（F-248）。
- **俱乐部内部的转让和福利。** ACS 会员 Al Bardo 在通讯上向会员卖芯片（F-229）；Southwest Technical Products 给 ACS 会员 1 美元折扣（F-241）；1970 年的求购栏（F-215）；1972 年的"TTY Parts for Sale"和"Computer Parts for Sale"栏目我看了原文，是会员之间买卖器材的园地，但没有写成事实。
- **零件难买。** 1974 年 7 月号上 Don Lancaster 回答读者"哪里买 Signetics 的 IC"：找 Signetics，"要排很长的队"（F-242）。Wikipedia 的概括：装 Mark-8 的人得自己从各处凑齐零件（F-243）。

### 推理

1974 年夏天的真实顺序大概是这样：看到 7 月号 → 寄 5 美元多买资料包（三周内寄出）→ 寄 47.50 美元订板子（头 100 套有现货，之后等一两个月）→ 按零件清单去邮购广告和旧货摊凑 TTL、1101 存储器和 8008。8008 是清单里最贵的一件：官方价 120 美元，相当于 1974 年 5 月起每小时 2 美元的联邦最低工资干 60 个小时（F-251）；会找的话 50 美元能拿下。

## 3. 问题 3：1974 年爱好者的典型画像

### 结论

- **职业。** 有据可查的 1974 年 Mark-8 制作者和周边的人：设计者 Titus 是化学研究生（F-282）；Terry Ritter 是工程学院三年级学生（F-248）；George Overfelt 是技术员，早年在 Sandia Corporation 装过电脑（F-250）；Ritter 页面上自称后来跟另一位 ham 通联。ACS 1966 年创刊时的来信者"许多是工程师"，不少在 IBM、Univac、GE、Honeywell 做逻辑或存储设计，5 人留了业余无线电呼号（F-244，注意是 1966 年）。1975 年 Homebrew 的会员多数有电子工程或编程背景（F-261）；SCELBI 的套件三分天下，学校、企业、爱好者各三分之一（F-263）。
- **他们为什么会用电脑。** Wikipedia 的 Altair 条目给了两条背景：大学已经要求理工科学生修了十年程序课（F-264）；电子爱好者 1974 年正在转向数字电压表、频率计这类数字项目（F-265）。Radio-Electronics 1974 年 7 月号的读者来信里有一个离毕业还有一年的电子工程本科生（F-255）。
- **钱。** 官方口径的锚点：联邦最低工资 1974 年 5 月 1 日起 2.00 美元一小时（F-251）；普查局报告 1973 到 1974 年家庭收入中位数涨 7%（括注 12,840 美元），涨幅低于物价（F-252）；户主全年全职工作的家庭中位数 16,070 美元（F-253）。对照 Mark-8 的 300 美元和 8008 的 120 美元，这是一笔要认真攒的钱。Ritter 的原话是"刚够钱买一套板子和足够的处理品零件"（F-248）。
- **杂志。** 1974 年能看的只有电子类和业余无线电类杂志：Radio-Electronics（年订 7 美元，零买 60 美分，F-254）、Popular Electronics（1974 年 4 月号有 Lancaster 的 ASCII 键盘，F-219）、《73》在 1974 年末开始登计算机文章（F-257）、非营利的《Creative Computing》（F-259）。专门的微电脑杂志都是后来的：Carl Helmers 的 ECS 1975 年 1 月才成月刊，400 个订户（F-258）；Byte 1975 年 9 月创刊（F-256）。
- **俱乐部。** 1974 年就是 ACS：会费 5 美元，通讯每两三个月一期（F-245），Titus 本人就是会员（F-246）。围绕 Mark-8 很快有了用户组：加州 Lompoc 的 Micro-8 用户组"原本是 Mark-8 用户组"（F-247）。Intel 也有用户组，入会要贡献软件或每年 100 美元（F-266）。Homebrew Computer Club 1975 年 3 月 5 日才在车库开第一次会（F-260），会员之间交换零件、电路和信息，散会后去 Safeway 停车场接着交换（F-262）——**1974 年的剧情里不能出现 Homebrew**。

### 没查清的

- 1974 到 1976 年针对爱好者或 Altair 用户的统计调查（职业比例、平均收入）没拿到原文。检索指向 MITS 的《Computer Notes》和 asau.ru 上的一本书，后者 PDF 超过 10MB，抓取工具拒收；我没有绕路去抓，也没有采用检索摘要里的数字。

## 4. 问题 4：Mark-8 之后（只给尾声用）

### 结论

- **时间线。** Mark-8 上 1974 年 7 月号 Radio-Electronics 的封面时，Popular Electronics 正在评估 Jerry Ogden 的电脑训练器项目，于是把它搁下，去找"一台真正的电脑"（F-274）。ACS 通讯 1974 年 11 月号已经预告 PE 的 1975 年 1、2 月号要登 MITS 的 Altair 8800（F-278）。1975 年 1 月号在 1974 年 12 月 19 日上架报摊，圣诞前一周（F-270）。
- **是什么、多少钱。** MITS（新墨西哥州 Albuquerque）的 Altair 8800，基于 Intel 8080；套件 439 美元，整机 621 美元（F-268、F-269）；靠杂志广告邮购（F-272）；没有屏幕，照样要接串行终端或电传（F-271）。
- **和 Mark-8 的关系。** Mark-8 和 TV Typewriter 都只是图纸加空白板，零件自己凑；PE 的编辑要的是一个装在像样机箱里的完整套件（F-275）。Wikipedia 的概括是：Mark-8 促使 PE 动手，六个月后有了 Altair（F-273）。
- **可以入画的细节。** 杂志封面上的 Altair 是个只装了开关和 LED 的空箱子，因为寄给编辑部的样机在铁路快递罢工中丢了（F-276）；Roberts 对银行说能卖 800 台，1975 年 2 月收到 1,000 台订单（F-277）；Paul Allen 把 Altair BASIC 装在纸带上带去 Albuquerque（F-279）。
- **1974 年底 Mark-8 本身还有后续。** 1974 年 12 月号 Radio-Electronics 登了关于 Mark-8 的读者来信和设计者的答复，包括怎样弄到零件（F-280）。到 1975 年 3 月，ACS 通讯转述的评论已经在挑 Mark-8 的毛病（F-281）。

### 没做的检查

《Popular Electronics》1975 年 1 月号原刊没有打开。Altair 的价格、日期、8080、MITS 都取自 Wikipedia 的 Altair 8800 条目（我读了全文，摘句照抄），加上 ACS 通讯 1974 年 11 月号的预告作旁证。

## 5. 问题 5：泰特斯本人（只收可核实的）

- 1974 年：Virginia Tech 的化学研究生（F-282）；为了卖 Mark-8 套件暂停了研究生学业（F-283）；本人是 ACS 会员（F-246）。
- 他说 Mark-8 项目的用意是"向其他爱好者和实验者表明他们可以拥有自己的电脑"（F-288）。
- 之后的经历：Bugbook 系列 1974 年起出版，部分册子有他和 Larsen 的参与（F-289）；一个类似的 8080 设计授权给 E&L Instruments 做成 MMD-1（F-290）；1978 年拿到化学博士；到 1998 年是《Test & Measurement World》和《Test & Measurement Europe》的副总裁兼编辑总监（F-284）；2014 年的记述说他一直在电子行业刊物做编辑和作者，兼做数字电路顾问（F-285）。
- 外界给的地位：波士顿 The Computer Museum 把他列为 1974 年第一个把个人电脑套件推向市场的人（F-286）；他的 Mark-8 在史密森尼"Information Age"展区（F-287，1998 年文章的说法）。

**有争议的一条（F-267，disputed，不得进台词和知识卡）：** Mark-8 资料包和板子的销量。Titus 1999 年接受 Blinkenlights 网站采访时说，他查了自己的报税单，Radio-Electronics 卖了约 7500 册、Techniques 卖了约 400 套板子；Wikipedia 的 Mark-8 条目写"几千册、约一百套板子"，挂着"需要出处"的标记。

brief 第 2 节规定泰特斯只以设计手册作者的身份出现、其他真实人物不出真名，所以这些事实主要给知识卡和尾声的旁白用。

## 6. 逐条事实的出处一览

行号指 `research/downloads/hobbyist_1974/acs_newsletters.txt`（`pdftotext -layout` 生成）。

| id | 一句话 | 出处 | 摘句（照抄，OCR 源未改） |
|---|---|---|---|
| F-201 | ASR 型内置八单位纸带阅读器和穿孔器 | Wikipedia Model 33 | "Model 33 ASR (Automatic Send and Receive), which has a built-in eight-hole punched tape reader and tape punch;" |
| F-202 | KSR 型没有阅读器和穿孔器 | 同上 | "Model 33 KSR (Keyboard Send and Receive), which lacks the paper tape reader and punch;" |
| F-203 | 阅读器在左前方，START/STOP/FREE 拨杆；穿孔器在它后面 | 同上 | "The left-front unit is the tape reader with its three-position START/STOP/FREE lever in the STOP position." |
| F-204 | 穿孔器要用涂油的纸带 | 同上 | "The tape punch required oiled paper tape to keep its mechanism lubricated." |
| F-205 | 阅读器用金属探针机械探测孔 | 同上 | "Sensing of punched holes by the paper tape reader is done by using metal pins which mechanically probe for their presence or absence." |
| F-206 | 穿孔器和阅读器不能独立使用 | 同上 | "Independent use of the paper tape punch and reader is not possible with the Model 33 ASR." |
| F-207 | 阅读器和穿孔器能处理八位数据 | 同上 | "The paper tape reader and punch can handle eight-bit data" |
| F-208 | 110 波特，七位 ASCII 加偶校验、两个停止位，只有大写 | 同上 | "with one (even) parity bit and two stop bits, with a symbol rate of 110 baud, but it only supports an upper-case subset of that code" |
| F-209 | 到 1975 年产量超过 50 万台 | 同上 | "Over a half-million 33s were made by 1975" |
| F-210 | 1963 年新机约 1000 美元 | 同上（引 Lancaster 1976） | "The Model 33 originally cost about $1000" |
| F-211 | 1976 年新的 RO 约 600 美元 | 同上 | "In 1976, a new Model 33 RO printer cost about $600" |
| F-212 | 1975 年 8 月 MITS 价目表：ASR 1500 美元，无套件 | Wikipedia Altair 8800 | "Teletype Model 33 ASR \| N/a \| $1,500"（表头 Description / Kit price / Assembled） |
| F-213 | 1963 年 TWX 改用 Model 33，110 波特 | Wikipedia Telex | "based on the new Teletype Model 33 teleprinter using a 110-baud modem and a subset of the seven-bit ASCII code without lower-case letters" |
| F-214 | 1972 年：ASR-33 约占自制电脑项目成本的 40% | ACS PDF 第 138–139 页，行 7620–7621、7697–7700 | "My maohine must have cost $1200 plus the ASR-33." |
| F-215 | 1970 年：求购"能修好的 ASR-33 或 KSR-33" | ACS PDF 第 111–112 页，行 6168–6169、5948–5949 | "He would also like to locate a repairable ASR-33 or KSR-33 Tele-" |
| F-216 | 1969 年：Model 28 ASR 处理品价 1300 美元起 | ACS PDF 第 82 页，行 4530–4533 | "commercial-surplus prioed at $1300" |
| F-217 | 1966 年：ACS 列出二手 Teletype 器材商 | ACS PDF 第 9 页，行 456–487 | "Where to BUl Used TeletYpe GaR" |
| F-218 | 1974 年：ham 大会是便宜器材来源，IBM I/O 打字机 50 美元 | ACS PDF 第 192 页，行 10633–10640 | "I have found that ham con- ventions are great sources of cheap equipment." |
| F-219 | 1974 年：ASCII 键盘套件 39.50 美元，"半台 ASR-33" | ACS PDF 第 194–195 页，行 10780–10785、10816–10819 | "forms half an ASR-33 Teletype at a very reasonable oost." |
| F-220 | 1974 年：移位寄存器接电传约 6.50 美元元件 | ACS PDF 第 199 页，行 11043–11055 | "total component cost to only about $6.50." |
| F-221 | Ritter 用 1930 年代老电传，接口自制 | ciphersbyritter.com | "I think this machine was from the 1930's" |
| F-222 | 1974 年 11 月：CT-1024 视频终端套件 175 美元 | ACS PDF 第 197 页（通讯第 2 页），行 10933–10942 | "net or power supply is $175" |
| F-223 | 1975 年：ADM-3 等哑终端冲击电传 | Wikipedia Model 33 | "the low-cost ADM-3 (1975) began to undercut the market for Teletype terminals" |
| F-224 | Mark-8 文章：输出锁存模块可接"例如电传" | R-E 1974-07，第 29–33 页 | "such as a teletype or perhaps the Radio -Electronics TV Typewriter" |
| F-225 | 8008 向 Intel 买 120 美元 | R-E 1974-07，第 29–33 页（文末零件清单后） | "at a cost of $120.00." |
| F-226 | 8008 于 1972 年 4 月进目录，定价 120 美元 | Wikipedia Intel 8008 | "put it in their catalog in April 1972, priced at US$120" |
| F-227 | 1974 年 6 月："别处 50 美元左右" | ACS PDF 第 190 页，行 10538–10539 | "8008 from Intel is $120, but can be had for $50 or so elsewhere." |
| F-228 | 1973 年 Godbout 邮购广告 8008 卖 50 美元 | ACS PDF 第 192 页，行 10625–10629 | "an ad in 1973 offer- ing the 8008 for $50" |
| F-229 | 1975 年 3 月：会员间 8008 卖 40 美元 | ACS PDF 第 204–205 页（跨页），行 11346–11352 | "8008 for $40, 8008-1 for $60" |
| F-230 | 8080 于 1974 年 4 月推出，单片 360 美元 | Wikipedia Altair 8800 | "Intel set the single unit price at $360" |
| F-231 | 1101 存储芯片批量约 1.80 美元 | ACS PDF 第 190 页，行 10540–10542 | "available in quantity for about $1.80 eaoh." |
| F-232 | 最小 Mark-8 约 300 美元 | ACS PDF 第 190 页，行 10513–10514、10559–10561 | "a minimum Hark-8, with 256 8-bit words, is about $300." |
| F-233 | 六块板一套 47.50 美元，Techniques Inc. | R-E 1974-07，第 29–33 页（文末零件清单后） | "Complete set of six boards (1 of each) $47.50" |
| F-234 | 上市时只有 100 套现货，之后等 6–8 周 | R-E 1974-07，第 29–33 页（文末零件清单后） | "Techniques had 100 sets of boards in stock when this issue went on sale." |
| F-235 | 52 页资料包 5 美元加邮费（第一类邮件 5.50） | R-E 1974-07，第 29 页 | "The cost of this 52 -page package is $5.00 plus postage." |
| F-236 | 处理品市场上有很多好电源 | R-E 1974-07，第 29–33 页（正文末段） | "There are many good power supplies on the surplus market" |
| F-237 | Poly Paks 邮购零件广告 | R-E 1974-07，第 97 页 | "POLY PAKS P.O. BOX 942R. LYNNFIELD.MASS. 01940" |
| F-238 | SWTP 键盘编码器套件 39.95 美元含邮费 | R-E 1974-07，第 74 页 | "KDB -1 Kit $39.95 ppd" |
| F-239 | Edmund Scientific："许多难得的处理品特价" | R-E 1974-07，第 99 页之后的那一页 | "many hard -to -get surplus bargains" |
| F-240 | 巴尔的摩一家周六对公众开放的器材店 | ACS PDF 第 195 页，行 10808–10821 | "Open to the pUblio saturdays, 9:30 to 5:00." |
| F-241 | ACS 会员在 SWTP 买 TTL Cookbook 7.95 美元 | ACS PDF 第 194 页，行 10733–10735、10782–10785 | "The prioe is $7.95 from Southwest Teoh- nioal Products" |
| F-242 | Signetics 的 IC"要排很长的队" | R-E 1974-07，第 16 页 | "Answer - from Signetics (long back order)." |
| F-243 | 装 Mark-8 的人自己凑零件 | Wikipedia Mark-8 | "Prospective Mark-8 builders had to gather the various electronics parts themselves from various sources." |
| F-244 | 1966 年 ACS 来信者多为工程师，5 人有 ham 呼号 | ACS PDF 第 2 页，行 68–80 | "Many are engineers; several work for com- puter manufacturers (IBM, Univac, GE, Honeywell)" |
| F-245 | ACS 会费 5 美元，通讯每两三个月一期 | ACS PDF 第 195 页，行 10788–10803 | "send $5 to: Stephen B. Gray" |
| F-246 | Titus 是 ACS 会员 | ACS PDF 第 190 页，行 10559–10561 | "ACS member Jonathan Titus" |
| F-247 | Micro-8 用户组"原本是 Mark-8 用户组" | ACS PDF 第 203 页，行 11277–11287 | "It was originally th~ 1-1ark-8 user group" |
| F-248 | Ritter：工程学院三年级，刚够钱买板子和处理品零件 | ciphersbyritter.com | "a Junior in the Engineering school at the University of Texas at Austin" |
| F-249 | Ritter 的 Mark-8 到 1974 年 10 月能运行 | 同上 | "by October 1974 the computer did work" |
| F-250 | Overfelt：一期一期买板子；职业是技术员 | retrotechnology.com/dri/8008_overfelt_1.txt | "I kept buying the boards, one at a time" |
| F-251 | 联邦最低工资 1974 年 5 月 1 日起 2.00 美元 | DOL | "May 1, 1974 \| $2.00 \| $2.00" |
| F-252 | 1973→1974 家庭收入中位数涨 7%（括注 12,840 美元），低于物价涨幅 | Census P60-101 | "the 7 percent increase in median family income ($12,840) from 1973 to 1974 was less than the rise in prices" |
| F-253 | 户主全年全职的家庭，1974 年中位数 16,070 美元 | Census P60-101 | "The median income of the latter group was $16,070 in 1974" |
| F-254 | R-E 年订 7 美元，零买 60 美分 | R-E 1974-07，第 3 页 | "Single copies 60c." |
| F-255 | R-E 读者：离毕业还有一年的电子工程本科生 | R-E 1974-07，读者来信栏（第 16 页之后） | "I am a year from graduating with my Bachelors degree in Electronic Engineer- ing from DeVry Tech." |
| F-256 | Byte 1975 年创刊；个人电脑先是以套件形式登在电子杂志封底广告里 | Wikipedia Byte | "shortly after the first personal computers appeared as kits advertised in the back of electronics magazines" |
| F-257 | 《73》1974 年末起登计算机文章 | 同上 | "In late 1974 and throughout 1975, 73 published a number of articles on the use of computers" |
| F-258 | Helmers 的 8008 机器 1974 年连载；ECS 月刊 400 订户 | 同上 | "In January 1975 this became the monthly ECS magazine with 400 subscribers." |
| F-259 | 《Creative Computing》：非营利，每年 6 期 | ACS PDF 第 199 页，行 11043–11052 | "Thls ls a new, non-protlt magazlne" |
| F-260 | Homebrew 1975 年 3 月 5 日在车库开第一次会 | Wikipedia Homebrew | "The first meeting of the club was held on March 5, 1975, in French's garage" |
| F-261 | Homebrew 会员多有电子工程或编程背景 | 同上 | "had an electronic engineering or computer programming background" |
| F-262 | Homebrew 交换零件、电路、信息；停车场交换会 | 同上 | "trade parts, circuits, and information" |
| F-263 | SCELBI 套件：学校、企业、爱好者各三分之一 | ACS PDF 第 202 页，行 11227–11229 | "A third of the SCELEI computer kits are sold to schools, a third to busi- nesses, a third to hobbyists." |
| F-264 | 十年来大学要求理工科学生修程序课 | Wikipedia Altair 8800 | "For a decade, colleges had required science and engineering majors to take a course in computer programming" |
| F-265 | 电子爱好者转向数字项目 | 同上 | "Electronics hobbyists were moving on to digital projects such as digital voltmeters and frequency counters." |
| F-266 | Intel 用户组：贡献软件或每年 100 美元 | ACS PDF 第 190 页，行 10526–10528 | "by paying $100 a year" |
| F-267 | **disputed** 资料包和板子的销量 | retrotechnology.com 对 Wikipedia Mark-8 | "sold about 7500 of the $5 [construction] booklets" 对 "A couple of thousand booklets" |
| F-268 | Altair 8800 登上 1975 年 1 月号 PE 封面 | Wikipedia Altair 8800 | "featured on the cover of the January 1975 issue of Popular Electronics" |
| F-269 | 套件 439 美元，整机 621 美元 | 同上 | "Kit: US $439" "Assembled: US $621" |
| F-270 | 1974 年 12 月 19 日上架报摊 | 同上 | "began appearing on newsstands on December 19, 1974" |
| F-271 | 没有屏幕，要接串行终端或电传 | 同上 | "would have to be connected to a serial terminal or teletype to have any output" |
| F-272 | 靠杂志广告邮购 | 同上 | "sold by mail order through advertisements in Popular Electronics, Radio-Electronics" |
| F-273 | Mark-8 促使 PE 动手，六个月后有 Altair | Wikipedia Mark-8 | "just six months later, in January 1975" |
| F-274 | PE 当时在评估 Ogden 的训练器，因 Mark-8 搁置 | Wikipedia Altair 8800 | "The computer trainer was put on hold and the editors looked for a real computer system." |
| F-275 | Mark-8 只是图纸加空白板；PE 要完整套件 | 同上 | "just a detailed set of plans and a set of bare printed circuit boards" |
| F-276 | 封面上是只装了开关和 LED 的空箱 | 同上 | "The computer on the magazine cover is an empty box" |
| F-277 | Roberts 预计卖 800 台；2 月收到 1,000 台订单 | 同上 | "In February MITS received 1,000 orders for the Altair 8800." |
| F-278 | ACS 1974 年 11 月号预告 Altair | ACS PDF 第 196 页，行 10853–10857 | "de.oriptlve artiole on the Altalr 8800 oomputer kit trom MITS" |
| F-279 | Altair BASIC 用纸带交付 | Wikipedia Altair 8800 | "Altair BASIC (aka MITS 4K BASIC), on a paper tape" |
| F-280 | R-E 1974 年 12 月号登 Mark-8 来信和设计者答复 | ACS PDF 第 196 页，行 10895–10899 | "with anlwera by the deligner" |
| F-281 | 1975 年 3 月 ACS 转述对 Mark-8 的批评 | ACS PDF 第 203 页，行 11263–11269 | "it's also a meohani- oal nightmare" |
| F-282 | Titus 当时是 Virginia Tech 化学研究生 | Wikipedia Mark-8 | "a Virginia Tech graduate student in chemistry" |
| F-283 | 为卖 Mark-8 暂停研究生学业 | VT Magazine 1998 | "Titus had put his graduate work on hold while he marketed his Mark-8 computer kit." |
| F-284 | 1978 年化学博士；1998 年任 Test & Measurement World 副总裁兼编辑总监 | 同上 | "finished his Ph.D. in chemistry in 1978" |
| F-285 | 此后在电子行业刊物做编辑、作者和顾问 | retrotechnology.com/dri/titus.html | "in the electronics trade journals as a trade journal editor and author" |
| F-286 | The Computer Museum 列他为 1974 年第一个卖个人电脑套件的人 | VT Magazine 1998 | "the first person to market a personal computer kit" |
| F-287 | Mark-8 在史密森尼 Information Age 展区 | 同上 | "resides in the Smithsonian Institution's "Information Age" display" |
| F-288 | 项目用意：让爱好者知道自己也能有电脑 | retrotechnology.com/dri/titus.html | "show other hobbyists and experimenters they could have their own computer" |
| F-289 | Bugbook 系列 1974 年起出版，部分有 Titus 参与 | retrotechnology.com/dri/titus.html、VT Magazine 1998 | "the "Bugbook" series starting in 1974" |
| F-290 | 类似的 8080 设计授权 E&L 做成 MMD-1 | retrotechnology.com/dri/titus.html | "licensed to E&L Instruments as the MMD-1 or Mini Micro Designer" |

## 7. 线索的落实情况

| 线索 | 结果 |
|---|---|
| en.wikipedia.org/wiki/Altair_8800 | 读了全文，F-212、F-230、F-264、F-265、F-268 到 F-277、F-279 |
| en.wikipedia.org/wiki/Homebrew_Computer_Club | 读了全文，F-260 到 F-262。1975 年 3 月才成立，1974 年的剧情用不上 |
| en.wikipedia.org/wiki/Byte_(magazine) | 读了全文，F-256 到 F-258。1975 年 9 月才创刊 |
| en.wikipedia.org/wiki/Teletype_Model_33 | 读了全文，F-201 到 F-211、F-223。**没有二手价，没有租赁，没有学校处理品** |
| oldcomputermuseum.com 的 Mark-8 页 | **没找到。** `mark8.htm`、`mark8.html` 都 404；首页、`My_Collection.html`、`links.html` 都没有 Mark-8 或 Teletype 的链接。检索摘要显示该站曾有 "Mark-8 Minicomputer" 和 "Teletype ASR-33" 两页，现已不在原地址 |
| ciphersbyritter.com/MARK8/MARK8.HTM | 读了全文，F-221、F-248、F-249。页面最后更新于 2002 年，是 1974 年亲历者的回忆 |
| Virginia Tech 1998 年的文章 | 找到并存档：<https://www.archive.vtmag.vt.edu/sum98/feature2.html>，作者 Su Clauson-Wicker，1998 年夏季号。F-283、F-284、F-286、F-287、F-289 |
| （线索之外）en.wikipedia.org/wiki/Mark-8、Intel_8008、Teletypewriter_Exchange_Service | F-226、F-243、F-267、F-273、F-282；Telex 条目只贡献 F-213 |
| （线索之外）retrotechnology.com | F-250、F-267、F-285、F-288 到 F-290 |
| （线索之外）DOL、Census | F-251 到 F-253 |

## 8. 本地留存的下载件

都在 `research/downloads/hobbyist_1974/`：

- `acs_newsletters.pdf`（Computer History Museum 档案，245 页）和 `acs_newsletters.txt`（`pdftotext -layout` 的结果，行号见第 6 节）。PDF 页码换算：1966 年 8 月号第 1 页 = PDF 第 1 页；1966 年 10 月号第 1 页 = PDF 第 8 页；1969 年 10 月号第 1 页 = PDF 第 82 页；1970 年 8 月号第 1 页 = PDF 第 110 页；1972 年 3 月号第 1 页 = PDF 第 138 页；**1974 年 6 月号第 1 页 = PDF 第 190 页；1974 年 11 月号第 1 页 = PDF 第 196 页；1975 年 3 月号第 1 页 = PDF 第 202 页**。
- `vt_mag_1998_feature2.html`（Virginia Tech Magazine 1998 年文章）。
- `retrotech_titus.html`、`retrotech_8008_overfelt_1.txt`（retrotechnology.com 两页）。
- `ocm_`、`ocm_My_Collection.html`、`ocm_links.html`（oldcomputermuseum.com 三个索引页，用来确认 Mark-8 页已不存在）。
- Radio-Electronics 1974 年 7 月号的扫描件**没有**下载成功（curl 被 403 拒绝），文本是用 webReader 读的，没有本地副本。杂志页码按 OCR 里夹在正文中的页码数字推得，个别不一定准：目录和定价在第 3 页；读者来信栏从第 16 页起，Lancaster 答读者问在第 16 页；Mark-8 文章在第 29 到 33 页，5 美元资料包在第 29 页，120 美元、47.50 美元、100 套现货和处理品电源几句在文末零件清单之后；SWTP 广告在第 74 页；Poly Paks 广告在第 97 和 99 页；Edmund 广告在第 99 页之后的那一页。

## 9. 检索和抓取记录（41 次）

- webReader 15 次：Mark-8、Altair 8800、Teletype Model 33、Intel 8008、Byte、Homebrew、Telex 七个维基条目；Mark-8 条目第二次（想取外链，没取到）；ciphersbyritter；retrotechnology 的 Titus 页；Radio-Electronics 1974-07 PDF；DOL 最低工资表；Census P60-101 页；oldcomputermuseum 两次失败。
- WebSearch 10 次：VT 文章地址、Titus 生平、VT 文章第二次、8008 价格、二手 ASR-33 三次、Altair 用户调查、ACS、人口普查收入中位数。
- curl 14 次：ACS 通讯 PDF（误下了两遍，已删一份）、VT 文章、retrotechnology 两页、Overfelt 访谈、oldcomputermuseum 五个地址、worldradiohistory 一次 403、census.gov 一次连接重置、Wikipedia 两次连接失败。
- WebFetch 2 次：Wikipedia Intel 8008 超时；asau.ru 的书 PDF 超过 10MB 被拒。
