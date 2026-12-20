# 考据笔记：Mark-8 硬件（topic `mark8_hardware`）

考据员·Mark-8 硬件。事实文件：`research/facts-mark8_hardware.json`（id 从 `F-501` 起，共 60 条）。
抓取与检索合计 37 次（含失败和重复），上限 45。逐条清单见文末。

## 0. 我做的决定

| 事项 | 决定 | 理由 |
|---|---|---|
| 事实 id 号段 | 用 `F-501` 起 | 三个考据员并行写各自的 facts 文件，`docs/json-schemas.md` 只规定 `F-` 加三位数字，脚本没有分配号段。另两位多半从 `F-001` 起，我避开低段以免合并时撞号。 |
| “约 5 美元”对“50 美元一套” | 不是两种说法，是两样东西 | 原刊写明：5 美元是 52 页的资料包，六块空电路板一套 47.50 美元。见第 2 节。 |
| 整机总成本 | 两条分开的 `verified`（350 和 278），不记 `disputed` | 两个数字来自不同的人、不同的机器、不同的时间，各自是“某人这样说”的可核对陈述，不是对同一个量的矛盾说法。编剧若要报数，见 3.6 的用法建议。 |
| 销量 | 记 `disputed` | 手册销量、电路板套装销量各有一个 contemporaneous 来源和泰特斯本人的回忆对不上，见第 2 节。 |
| 原刊 OCR 的错字 | 引文照录，陈述里写正确的值 | worldradiohistory 扫描件的文字层把 µs 认成 ps、把 1101 认成 1 101。复核员打开同一出处看到的就是这份 OCR。 |

## 1. 出处一览

| 代号 | 出处 | 怎么读到的 | 性质 |
|---|---|---|---|
| S1 | Radio-Electronics 1974 年 7 月号整期扫描，https://www.worldradiohistory.com/Archive-Radio-Electronics/70s/1974/Radio-Electronics-1974-07.pdf | curl 被 Cloudflare 挡（403），webReader 取到整期 OCR 文字 | 一手 |
| S2 | 当年 5 美元资料包的扫描件，https://www.8008chron.com/mark8.pdf（48 页，页码与 PDF 页序一致） | curl 下载到 `research/downloads/mark8_hardware/chron_mark8.pdf`，pdftoppm 渲染后用 Read 看图 | 一手（图像扫描，无文字层） |
| S3 | Jon Titus《The Mark-8 Minicomputer, Part 1: The Beginning … memories of the machine from its designer》，1999-03-21 定稿，https://bytecollector.com/archive/mark_8/Misc/JonTitusStory.PDF | webReader | 设计者本人回忆（一手口述） |
| S4 | Su Clauson-Wicker《Pioneers in microprocessor technology》，Virginia Tech Magazine，1998，https://www.archive.vtmag.vt.edu/sum98/feature2.html | webReader | 校方刊物 |
| S5 | Hackaday 2023-12-16《Forget The Altair! Remember The Mark-8!》及泰特斯本人在评论区的留言，https://hackaday.com/2023/12/16/forget-the-altair-remember-the-mark-8/ | webReader | 二手文章，加设计者本人留言 |
| S6 | People's Computer Company 报，Vol. 3 No. 4（封面上印 MARCH '75），Computer History Museum 档案扫描，https://archive.computerhistory.org/resources/access/text/2017/09/102661095/102661095-05-v3-n4-acc.pdf | curl 下载到 `research/downloads/mark8_hardware/chm_core_102661095-05.pdf`，pdftotext 加看图 | 一手（当时的读者来信和 Micro-8 用户组通讯；文字层 OCR 很差） |
| S7 | Terry Ritter《A Mark-8 Experience》，https://ciphersbyritter.com/MARK8/MARK8.HTM | webReader | 1974 年亲手装过一台的人的回忆 |
| S8 | Computer History Museum 时间线 1974 年条目，https://www.computerhistory.org/timeline/computers/ | curl 后本地抽文字 | 二手 |
| S9 | Wikipedia《Mark-8》，https://en.wikipedia.org/wiki/Mark-8 | webReader | 二手 |
| S10 | mark-8.com，https://mark-8.com/ | webReader | 二手（现代复刻板卖家），有一处错，见 1.3 |

worldradiohistory 的扫描件直接 curl 会得到 Cloudflare 的拦截页（HTTP 403，存下来的“PDF”其实是 4.5 KB 的 HTML）。我删掉了那两个假文件。

## 2. 问题 1：专题、期号、页码、泰特斯的身份

### 2.1 结论

- 刊名 Radio-Electronics，第 45 卷第 7 期，1974 年 7 月号，Gernsback Publications 在纽约出版，零售价每本 60 美分。
- 封面：`BUILD THE MARK-8`，`Your Personal Minicomputer`。
- 目录：`29 Build the Mark 8 Minicomputer … by Jon Titus`。
- 正文第 29 到 33 页。29 是起始页；33 页末尾是示例程序，紧接下一篇 `Selecting and Using`（Robert F. Scott）。
- 泰特斯当时是弗吉尼亚理工（Virginia Tech）化学系研究生，在读博士，研究里用 DEC PDP-8/L。他本人说得很直白：他不是电气工程师，学位全是化学的。

### 2.2 出处与原句

S1 目录和版权栏：
> VOLUME 45 NO. 7 JULY 1974SPECIAL FEATURE 29 Build the Mark 8 Minicomputer Your personal home -built computer. Use an ASCII keyboard input or tie in a TV Typewriter. Complete with expandable semiconductor memory. by Jon Titus

S1 版权栏：
> One -year subscription rate: U.S.A., U.S. possessions and Canada, $7. Pan - American countries, $8. Other countries. $8.50. Single copies 60c.

S1 封面（OCR 把两条封面标题穿插在一起，`How Calculator IC's Work` 是当月另一篇的标题）：
> BUILD THE MARK -8 IC's Work Your Personal Minicomputer

S3：
> I was a graduate student at Virginia Polytechnic Institute and State University (Virginia Tech) in Blacksburg, VA, working toward a Ph.D. in chemistry.

> By the way, I'm not an electrical engineer. My college degrees are all in chemistry, but I have always been involved with electronics in some way.

S4：
> a Virginia Tech engineering professor and a chemistry graduate student developed a consuming passion for tinkering with early microcomputers.

> Titus had put his graduate work on hold while he marketed his Mark-8 computer kit.

> Jon Titus finished his Ph.D. in chemistry in 1978

S5，泰特斯 2023 年在评论区的留言：
> At the time I was a grad student in Virginia Tech’s chemistry department aiming for a Ph.D.

### 2.3 推理和要注意的地方

- **页码范围**：S1 的 OCR 里能读到页码 30、32、33 都落在 Mark-8 的正文内，下一篇的标题紧跟在 33 页之后出现（原句 `053 007 RTUN /Unconditional return to main program 33Selecting and Usingby ROBERT F. SCOTT`）。Wikipedia 的引文也写 `45 (7): 29–33`。两条一致。
- **文章标题**：Wikipedia 参考文献里写成 `Build the Mark 8 Computer`，和原刊目录的 `Build the Mark 8 Minicomputer` 不一致，以原刊为准。
- **署名**：原刊目录只写 `by Jon Titus`。我读到的正文里没有作者简介，杂志没有交代他的身份。身份靠 S3、S4 和 S5 的本人留言。
- **mark-8.com 的错**：S10 写他是 `a graduate student in electrical engineering`。这和泰特斯本人的两段话（S3、S5）以及 S4 都相反。事实文件里不用 S10 的这句。
- CHM 时间线（S8）把名字写成 `John Titus`，原刊署名是 `Jon Titus`，全名 Jonathan A. Titus（S4、S9）。
- 泰特斯先找过 Popular Electronics，被拒（S3：`I also approached Popular -Electronics magazine, but they showed no interest.`）。这条属于“1974 年的爱好者”那个主题，我没写进事实。

## 3. 问题 2：5 美元的图册和电路板套装

### 3.1 结论

- 5 美元买到的是一份 52 页的补充资料包，由 Radio-Electronics 杂志社自己出售，定价 $5.00 另加邮费。寄到美国和加拿大的一类邮件价是 $5.50。
- 资料包里有：完整的制作说明、更多工作原理、八个实验、全尺寸印刷电路板图和零件布置图。我拿到的扫描件 S2 共 48 页：第 1 页是杂志封面，第 2 到 5 页是杂志文章，第 6 到 15 页是杂志上没有的 `Construction`、`Controls`、`Check-out and start-up` 和八个实验，第 16 到 22 页是电路图，第 23 到 47 页是 `PRINTED CIRCUIT BOARD PATTERNS`。
- 六块空电路板一套 $47.50，含美国境内运费，由新泽西州 Englewood 的 Techniques Inc. 出售，不经过杂志社。单块 $7.50 到 $10.50。
- 杂志上市时 Techniques 手里只有 100 套现货，卖完后要等 6 到 8 周。
- 所以“约 5 美元”和“50 美元一套”都对，说的是两样东西。CHM 时间线（S8）一句话里两个数都有：`Plans for the Mark-8 cost $5 and the blank circuit boards were available for $50.`，50 是 47.50 的约数。
- 销量查不清，见 3.4。

### 3.2 出处与原句

S1，第 29 页 `GET THE COMPLETE STORY`：
> we are making available a special package of additional data. This includes complete construction details, more data on how it works, a group of eight experiments you can perform with the computer and other important information. The cost of this 52 -page package is $5.00 plus postage.

S1，订购单：
> Mail your check or money order with the coupon to Radio -Electronics, Micro -Computer, P.O. Box 1307, Radio City Station, New York, N.Y. 10019. Pay- ment must be in U.S. currency.

> Brochure price $5.00, postage is addi- tional. - U.S., Canada First -class mail $5.50` - U.S., Canada Air -mail $5.65* - Foreign, Surface $5.90 - Foreign, Air -mail $7.30 Only these four methods of shipment can be provided.

> Brochures will be mailed within three weeks of receipt of your order.

S1，编者按：
> These details include full -size printed circuit patterns and parts layout overlays.

S1，第 32 页零件表下方的方框：
> A complete set of circuit boards is available for the Mark -8 Minicomputer from Techniques Inc., 235 Jackson Stree, Englewood, N.J. 07631. Prices include ship- ping charges inside the United States. Complete set of six boards (1 of each) $47.50

> CPU Board 7.50 Address Latch Board 10.50 Input Multiplexer Board 9.50 1K Memory Board 8.45 LED Register Display Board 8.45 Output Ports Board 8 50

（最后一个是 OCR 把 $8.50 认成了 `8 50`。六块单买合计 $52.90。）

> Techniques had 100 sets of boards in stock when this issue went on sale. When these boards are sold, there will be a 6 to 8 -week delay before additional boards become available.

S3：
> I had contracted with a circuit -board company (Techniques) in New Jersey to sell sets of circuit boards for about $50.

> Were the front panel and box plans included in the plans that Radio - Electronics magazine sold for $5? Or was the project just the boards? The project was just for the boards. I thought that most people would build their own cases to suit their needs.

> I also wrote some extra experiments that R -E published in a separate booklet.

### 3.3 推理

- 泰特斯说资料包“只管板子”，没有机箱和前面板的图纸。杂志的零件清单里倒是列了 `Metal case, red plastic filter`。两者不矛盾：清单告诉你要买什么，不给机箱图。Ritter 的机器一直没有机箱（S7：`Note the lack of a case, or even a frame to hold the cards.`），与此吻合。
- S2 是不是当年那份资料包：每页页脚印着 `RADIO-ELECTRONICS` 和页码，第 6 页起的内容正好是广告里说的 `complete construction details`，第 11 页起是八个实验，第 23 页起是全尺寸板图。和广告的描述逐项对得上。扫描件只有 48 页（第 48 页是空白页），广告说 52 页，差的 4 页我无法解释（可能是订购单、空白页或折页）。
- Wikipedia 的转述（`a US$5 booklet containing circuit board layouts and DIY construction project descriptions`）和原刊一致。

### 3.4 销量：三种说法，对不上

| 说法 | 出处 | 原句 |
|---|---|---|
| 手册约 7500 本，板约 400 套 | 泰特斯 1999（S3），他说查过旧报税单上的版税 | `It looks l ike Radio -Electronics sold about 7500 of the $5 booklets, which is far more that I would have remembered. About 400 sets of boards were sold.` |
| 同上，转述 | Hackaday 2023（S5） | `[Jon Titus], the designer, estimates that 7,500 plans were sold and about 400 sets of PCBs.` |
| 板“超过 2000 套” | Micro-8 用户组通讯，登在 1975 年 3 月的 PCC 报第 4 页（S6；文字层把句首的 R 认成 q） | `qesponse to this article has been phenomenal. Over 2000 PC board sets have been sold.` |
| 手册“两三千本”，板“一百来套” | Wikipedia（S9），带着 `citation needed` | `A couple of thousand booklets and some one hundred circuit board sets were eventually sold.[citation needed]` |

我的判断：泰特斯的数字有版税记录做依据，是四个里最可靠的；但它是 25 年后的回忆（`It looks like`），而且和当时的用户组通讯差了五倍，我无法判定谁对。两条销量都记成 `disputed`，写明出处。原刊那句“上架时只有 100 套现货”不是销量，是库存，单独记为 `verified`。

## 4. 问题 3：元件、价格、渠道、总成本

### 4.1 元件清单（S1 第 32 页零件表，S2 第 6 页）

| 板 | 集成电路 | 其他 |
|---|---|---|
| CPU 板 | 8008 ×1；7400 ×8；7476 ×3；7404 ×5；7474 ×2；74L04 ×3；7410 ×2；7420 ×1；7442 ×1 | 4000.000 kHz 晶体（EX 型，International Crystal，$3.95）；电容、电阻 |
| 输入多路器板 | Signetics 8263 ×2；8267 ×2；7400 ×1；7402 ×1；7442 ×1 | Molex 09-52-3081 插座 ×4 |
| 地址锁存板 | 74123 ×2；7400 ×5；74193 ×4 | Molex 插座 ×3 |
| 内存板 | 1101 / 1101A / 1101A1（256×1）×8，可选到 ×32；7442 ×1；7400 ×1 | 内存块跳线 |
| 输出锁存板 | 7475 ×8；7404 ×2；7402 ×1；7442 ×1 | Molex 插座 ×4 |
| LED 寄存器显示板 | MV-50 / MV-5020 红色 LED ×32；7404 ×6；7475 ×2；7442 ×1；7402 ×1 | 220 Ω ×32 |
| 控制面板 | 一个 LED；spdt 摇臂或钮子开关一组（OCR 作 `S1 thru Si l`，11 或 12 分不清）；S13 到 S17 五个自动弹回的瞬时开关 | 金属机箱、红色滤光片、电源线、焊锡 |

原句（S1）：
> IC1, IC,4, IC6, IC7, IC9, IC13, IC17, IC19- 7400 IC2, IC,3, IC14 -7476 Dual JK flip -flop IC5, IC11, IC16, IC20, IC21 -7404 IC8, IC12 -7474 dual D flip -flop IC22, IC23, IC25 -74L04 hex inverter, low power IC10, IC18 -7410 IC 15 -7420 IC24 -8008 Intel microprocessor IC26 -7442 decoder

> XTAL 1- 4000.000 -KHz crystal type EX ($3.95 from International Crystal, 10 N. Lee Street, Oklahoma City, OK)

> IC1, IC2 -8263 multiplexer (Signetics) IC3 -7400 IC4, IC5 -8267 multiplexer (Signetics) 106 -7402 IC7 -7442 decoder

> IC1, IC2 -74123 dual monostable IC3, IC4, IC5, IC6, IC7 -7400 IC8, IC9, IC10, IC11 -74193 programmable counter

> ICI thru I08 -7475 quad latch 109, IC10 -7404 IC11 -7402 1012 -7442

> D1 thru D32- MV -50, MV -5020 or equivalent Red, visible LED's ICI thru IC6 -7404 IC7, IC8 -7475 quad latch IC9 -7442 decoder IC10 -7402 P1 -Molex type 09 -52 -3081 connector R1 thru R32 -220 ohms

> S1 thru Si l -spdt switches, rocker or toggle S13 thru S17 -spdt momentary, spring return, rocker or toggle PS -Power supply, logic power supply available from Precision Systems, P.O. Box 6, Murray Hill, NJ 07974. +5 volts /8.5A and -12 volts/2.0A, adjustable to -9 volts. Also other voltages available. See text. Misc -Metal case, red plastic filter, line cord, hardware, hook -up wire, solder.

Ritter 自己买的东西（S7），和清单对得上：
> Then I had to order the right TTL digital logic chips, many disc capacitors, 32 "1101" 256-bit memory chips (a full 1K bytes!), 16 switches, 32 light-emitting diodes (LED's), and so on.

Ritter 说 16 个开关。按 S2 的 `Controls` 一节数：开关寄存器 8 个，INTERRUPT/JAM 1 个，RUN/SINGLE STEP 1 个，瞬时开关 5 个（SINGLE STEP、LAH、LAL、DEPOSIT、EXAMINE），合计 15；再加一个电源开关就是 16。电源开关是我的推测，原刊和 S2 里都没有明说。

### 4.2 1974 年的价格和渠道

| 东西 | 价格 | 渠道 | 出处 |
|---|---|---|---|
| Intel 8008 | $120.00 | 直接向 Intel 公司买（3065 Bowers Avenue, Santa Clara, CA 95051） | S1 |
| Intel 8008（1973 年） | $125 | 经销商，而且很少有经销商进货 | S3 |
| 六块空板 | $47.50 一套 | Techniques Inc.，Englewood, N.J.，邮购 | S1 |
| 资料包 | $5.00 + 邮费 | Radio-Electronics 杂志社，纽约邮政信箱，只收美元支票或汇票 | S1 |
| 晶体 | $3.95 | International Crystal，俄克拉何马城 | S1 |
| 电源（原型机用的） | $35.00 包邮 | Precision Systems，Murray Hill, N.J.，二手计算机电源 | S2 |
| 电源（代用品） | PRS-1 和 PRS-3 各 $25.00 | Wortek，Tarzana, Calif. | S1 |
| 电源（泛指） | 没给价 | `many good power supplies on the surplus market` | S1 |
| ASCII 键盘（48 键，带编码器） | KDB-1 套件 $39.95 包邮 | Southwest Technical Products，圣安东尼奥，同一期杂志的广告 | S1 |

原句（S1）：
> The microprocessor integrated circuit is available from Intel Corporation, 3065 Bowers Avenue, Santa Clara, CA 95051 at a cost of $120.00.

> There are many good power supplies on the surplus market that may be used with the Mark -8.

> A substi- tute, available from Wortek, 5971 Reseda Blvd., Tarzana, Calif. 91356 will work as well. Order part numbers PRS -1 and PRS -3, each $25.00

> KDB -1 Kit $39.95 ppd S WT Southwest Technical Products Corporation DEPT. RE 219 W. Rhapsody San Antonio, Texas 78216

S3：
> I wrote to Intel and asked for some sample devices because the 8008 chips sold for $125 each from distributors who carried the chips. (Not many distributor s carried them, because they didn't know what sort of market there was for them.)

S2 第 6 页：
> The power supply used with the prototype was a surplus computer power supply available from Precision Systems, P.O. Box 6, Murray Hill, N.J. 07974, for $35.00 postpaid.

电源的要求（S1）：
> The power supply requirements of the Mark -8 are +5 Vdc at 3 amps and -9 Vdc at 1.5 amps. Since regulation at these high cur- rent levels is critical we suggest that the power supply or supplies are purchased.

同一期杂志里 Poly Paks（Lynnfield, Mass.）的广告列了 74 系列 TTL 的邮购价，例如 SN7400 和 SN7404 二十个 1 美元，SN7442 每个 1.50 美元。这段 OCR 很乱（`5N7406 .45 5N7443 1.50` 这类），我没有把它写进事实，只在笔记里留个量级：一颗普通 TTL 门电路几毛钱。

1975 年的情况（S6 第 8 页，加州 Lemoore 的读者 Gary T. Post 的来信），故事发生在 1974 年，这几条只作背景。S6 的文字层很差，下面先列文字层，再列我看图（220 dpi）核对出的印刷原文：
> The Maxi-kit with IK memory (1·8008, QII resistoTJ, all. J disc CQpacltors, and QlI 74oo's, plus "2102's) for S145 is sold by At &: R Enterprises, P. a Box IOl1, Sunnyvale, Ca. 94088.

（看图核对：`The Maxi-kit with 1K memory (1-8008, all resistors, all .1 disc capacitors, and all 7400's, plus 8-2102's) for $145 is sold by M & R Enterprises, P. O. Box 1011, Sunnyvale, Ca. 94088.` 公司名称我看图读作 `M & R`，字小，不敢说十拿九稳，事实里不写公司名。）

> Bill Godbout Electronics, Box 2673, OaklQnd, Airport, CD. 94614, Advertising, in Feb. 75 issue, page 98 lists 8008's for $5a OU

（看图核对：`Bill Godbout Electronics, Box 2673, Oakland Airport, Ca. 94614, Advertising, in Feb. '75 issue, page 98 lists 8008's for $50.00.`）

> All of my suppliers have either Qdvertised in Radio--Electronics or been mentioned ill "LetteTJ to the Editor". since the TV typewriter artide..

（看图核对：`All of my suppliers have either advertised in Radio-Electronics or been mentioned in "Letters to the Editor", since the TV typewriter article.`）

同一页另一位读者（俄亥俄州托莱多的 James Fry）的广告：1K 静态内存（2102 或 2602）8 片 $65.00。只作背景。

### 4.3 没查到的价格

- **1101 内存芯片的单价**：原刊、资料包和泰特斯的回忆里都没有。检索到 1974 年 1 月《Popular Electronics》上一条邮购广告 `1101 256 Bit RAM — $3.25`（https://www.limpreur.info/books-and-magazines/Popular%20Electronics/1974/Poptronics-1974-01.pdf 的搜索摘要），但 curl 连不上这个站点，我没打开原件，所以不写进事实。
- Signetics 8263、8267 的价格：没查到。

### 4.4 整机总成本

| 估计 | 出处 | 原句 |
|---|---|---|
| 约 $350 | 泰特斯 1999（S3） | `Here comes one that they can build for about $350.` |
| $278.00（1K 内存的 Mark-8） | 读者 Gary T. Post，1975 年 3 月（S6 第 8 页） | 账单表：TV Typewriter 133.00、ASCII Keyboard 39.00、UART 35.00、Mark-8 with 1K words 278.00、合计 $485.00 |

$278 那一格在文字层里是 `27&00`，我看图确认是 `278.00`，合计也对得上（133 + 39 + 35 + 278 = 485）。这台不含电视机。

用原刊的标价算一个下限（我的算术，不是出处原话）：8008 $120 + 空板 $47.50 + 资料包 $5.50 + 晶体 $3.95 + 电源 $35（或 Wortek 的 $50）= $211.95（或 $226.95）。这还没算一百来颗 TTL 和内存芯片、32 个 LED、16 个开关、机箱。

**给编剧的用法**：台词里若要报数，说“三百多美元”最稳；350 是设计者本人的估计，278 是一位制作者 1975 年的实际账单。两者都远高于当年 60 美分一本的杂志，这正是“承”那一幕钱不够的来由。

## 5. 问题 4：电路板、前面板、时钟、内存

### 5.1 电路板

六块，一块一个模块（S1）：
> The basic Minicomputer consists of six modules: I. Main CPU module. 2. Memory Address /Manual Control module. 3. Input Multiplexer module. 4. Memory module. 5. Output module. 6. Readout module.

| 模块 | 管什么（S1 正文） |
|---|---|
| CPU | 8008 和接口逻辑；8008 是 MOS 电路，每个输出先用 74L04 缓冲；两相时钟 |
| Memory Address / Manual Control | HI 和 LO 两个 8 位地址锁存器（SN74193 可预置计数器），兼手工控制 |
| Input Multiplexer | 两个 8263 和两个 8267 多路器，决定内存、输入口 0、输入口 1、中断指令口谁的数据上 I/O 总线 |
| Memory | 1101 内存，最少 256 字节，一块板最多 1K |
| Output Latch | 四个 8 位输出锁存器；可以再加一块，多用三个，共七个输出口 |
| Readout（LED Register Display） | 32 个 LED：HI 地址、LO 地址、内存数据、输出端口 0 |

> Two 8 -hit input ports are provided for get- ting data into the computer and four 8 -bit output ports are provided to output data to external devices.

> Four output latches are provided on the Output Latch module and two of these modules may he used with the Mark -8. The second module may. however, only use three of the output latches.

板子的构造和互连（S1、S2、S3）：
> PRINTED -CIRCUIT BOARD ASSEMBLY is a stack of six 2 -sided boards. Molex connectors and cables are used to interconnect the boards and to connect the boards to the front -panel controls.

S2 第 6 页：
> The printed circuits are double sided, but the holes have not been plated through to keep the cost down.

> All six circuit boards are connected by a series of up to 41 wires which are laced through the bottoms of the boards. All but a few are parallel connections. This allows us to “fan” the boards open for testing after they have been connected. We also avoid the use of expensive and special connectors.

> Also allow about 3/4 to 1 inch between boards for convection cooling. The boards have been purposely made a large size to ease the job of trouble shooting and following PC conductor paths.

S3：
> The original boards got connected by wires threaded from board to board along one edge. Soldering in the boards made it difficult to make modifications. But the board-to-board wiring proved very reliable and it was a lot cheaper that using gold-plated fingers on the cards and edge connect ors on a bus.

内存板的跳线：四块板依次装 A/0、B/0、B/1、B/1 的跳线（S2 第 6 页的 MEMORY JUMPER CHART），板与板之间从上一块的 OUT 连到下一块的 IN。细节在 S2 第 6 页，事实文件里没有单列。

### 5.2 前面板

指示灯：32 个，分四组各 8 个（S1）：
> The LED Register Display module pro- vides you with a visual indication of the con- tents of the HI and LO address latches and the memory data in the selected memory lo- cation indicated by that address. Output port 0 is also located on the Readout module and it may be used in programming to give a visual output of a byte of data. Each of the output registers is represented by eight LED indicators, 1 = ON, 0 = OFF.

Ritter 的机器从上到下也是这四组（S7）：
> As I recall, the top bank of 8 LED's held the high-order 6 bits of the address (H), and the next bank was the lower 8 bits of the address (L). The next lower bank was the 8-bit memory data at the above address (M), and the bottom bank was just a visible output port.

控制面板上另有一个电源指示 LED（零件表 `Dl -MV -5020`）。S2 第 8 页说上电后 `The 5-volt and 9-volt LED indicators should light`，是两个指示灯；这和零件表里的一个对不上，我没查清是面板上有两个还是电源上有两个，没写进事实。

开关的功能，全部出自 S2 第 6 到 7 页的 `Controls` 一节：

| 开关 | 作用 |
|---|---|
| 开关寄存器，8 个 | 手工往计算机里送数据 |
| INTERRUPT/JAM | 拨到 JAM 时，开关寄存器的数据被压到 I/O 总线上；开机运行前必须拨回 INTERRUPT |
| RUN/SINGLE STEP | 全速运行，或一步一步走 |
| SINGLE STEP，瞬时 | 按一下走一个完整的计算机周期 |
| LOAD ADDRESS-HI（LAH），瞬时 | 把开关寄存器的数装进 HI 地址锁存器 |
| LOAD ADDRESS-LO（LAL），瞬时 | 装进 LO 地址锁存器 |
| DEPOSIT，瞬时 | 把开关寄存器的数写进刚寻址的内存单元，地址自动加一 |
| EXAMINE，瞬时 | 地址走到下一个单元，不改内容 |

原句：
> Since we are working with an 8-bit computer, eight switches are provided on the Interrupt Instruction Port. This is called the Switch Register or SR and it is one way to get data into the computer under manual control.

> The Mark-8 has a RUN/SINGLE STEP switch which allows us to either run the program at the normal computer speed of 50,000 steps per second, or a step at a time.

> When using any one of these next four controls, the INTERRUPT/JAM switch must be in the JAM position and the RUN/SINGLE STEP switch must be in the SINGLE STEP position.

> The memory address is automatically incremented when we actuate the DEPOSIT switch. This is done by using the SN74193 programmable counters as the address latches.

> You may have wondered, since there is no START pushbutton on the operators console.

没有 START 按钮，启动程序的办法（S2 第 7 页）：
> we return to the INTERRUPT mode and we enter 104 on the switches in the switch register. We then depress the INTERRUPT switch and then the SINGLE STEP switch. We then enter the low address of the start of the program on the switches and actuate SINGLE STEP, followed by the high address and the actuation of SINGLE STEP. We have now entered a multiple byte instruction. If we now switch to the RUN mode, the program will run.

停机：开关寄存器拨 377，按 INTERRUPT；再启动拨 300，按 INTERRUPT（S2 第 7 页，没单列成事实）。

### 5.3 时钟

- 原型机之外，Mark-8 用晶体振荡器产生两相时钟（S1、S2），晶体 4000.000 kHz（S1 零件表）。
- S2 第 8 页：`Since the Mark-8 uses a crystal clock, no clock adjustments are necessary.`
- 泰特斯为什么不用 Intel 原电路的单稳态时钟（S3）：
  > Intel's design relied on four monostables to create a two-phase clock needed by the 8008. I used a crystal oscillator, figuring that I might have difficulty finding a dual-trace scope to use during prototyp ing and debugging.
- 速度：每个字节 20 µs，一条指令 20 到 60 µs（S1）；全速每秒 50,000 步（S2）。
- **CPU 的时钟频率是多少赫兹，我没有直接出处。** 由 20 µs 一个机器周期可以推出两相时钟各 500 kHz，这是我的推算，不是原文。这个数归“8008 与电传”那个主题，请那边用 Intel 手册核实。

原句（S1）：
> The computer is controlled by a 2-phase clock supplied by a crystal oscillator which controls the pulse widths and frequency.

> The computer takes 20 ps to execute each byte of these instructions, so the time to execute any of the basic instructions may vary from 20 to Ell ps.

（S2 第 2 页的图像是 `The computer takes 20 µs to execute each byte of these instructions, so the time to execute any of the basic instructions may vary from 20 to 60 µs.`，OCR 把 µs 认成 ps、把 60 认成 Ell。）

### 5.4 内存

- 1101 型，256×1 位，P 沟道 MOS 静态 RAM；最少 8 片，得 256 字节。
- 一块板 32 片，1024 字节；最多四块板，4K。8008 本身能直接寻址 16K，所以 Mark-8 的 4K 是板子的限制，不是 CPU 的。
- 易失，断电即丢。
- Ritter 后来加了一块 2102 内存板，把内存补到 4K（S7：`Later I did use Molex socket-pins on an add-in 2102 memory board, which gave me a full 4K of main memory!`）。

原句（S1）：
> The 1101 random access memory or RAM is organized as a 256 x l -bit memory, so eight of the 1 101 type memories are used to give us 256. eight -bit words. This is the minimum configuration necessary for the operation of the Mark -8.

> Each memory module can hold 32 of the1 101 memories for a total of 1024 or 1K words of storage. Up to four Memory mod- ules may be used with the Mark -8, giving us a maximum 4K of storage space.

> The 1101 type memories are volatile semiconductor memories and information stored in them will be altered or lost if the power is shut off. If you want to save a program, leave the power on.

### 5.5 接口

- 原刊和资料包给的现成接口只有两种：ASCII 键盘（接输入口 0，用中断）和 1973 年 9 月那台 TV Typewriter。接 TV Typewriter 只用半个 SN7402 和半个 74123。
- **资料包里没有电传接口电路。** 我读了 S2 第 5 到 15 页的全部文字，没有电传、20 mA 电流环的内容。Ritter 的电传接口是自己设计制造的（S7：`I designed and built the interface from the computer to the teletype magnets`）。剧本“转”那一幕把电传接到串行接口上，按史实是制作者自己动手做的事。
- 原刊正文提到输出锁存器可以往外设送数据，`such as a teletype`，但没给电路。

## 6. 问题 5：工具、步骤、故障

### 6.1 手册怎么说（S2）

组装用的就是焊锡和低瓦数烙铁，没有提到绕接：
> Short pieces of wire are inserted into these holes and soldered on both sides of the board to give a continuous current path. Use a low-wattage soldering iron and be sure that pins and components are soldered to both sides of the board.

> It is best to use Molex-type IC connectors for the 8008 microprocessor integrated circuit since some tests will be performed before it is placed in its circuit. Do not put the circuit in its socket before the instructions tell you to do so.

零件表每块板的 `Misc` 一栏都是 `No. 24 wire, solder`（S1）。

步骤：
1. 按图核对零件方向，把元件两面焊牢；没有元件的孔穿短线，两面焊。
2. 8008 先放在插座外面。
3. 设输出锁存器和内存板的跳线；内存从最下面一行八片装起。
4. 六块板用最多 41 根线沿板底穿连；板顶少数几根线用 Molex 插座。
5. 装进机箱，板间留 3/4 到 1 英寸通风。
6. 通电检查（`Check-out and start-up`，第 8 页）。

通电检查四步（S2 第 8 页）：
> 1. Recheck the wiring of the switches and the modules. Be sure that all components and IC's are soldered on both sides of the PC boards. Check to be sure that wires have been soldered through the holes from side to side where there are no components. At this point, the External Interrupt jumper on the Memory Address/Manual module should be in place, and no external device should be connected to the Mark-8.

> Before connecting the power supply to the computer, turn it on and recheck the voltage levels. With the power OFF, connect the power supply to the computer. Place the control switches in the JAM and STEP modes. Set all switches in the switch register to 0. Be sure that the 8008 microprocessor IC is not in the circuit at this time.

> Voltages should read between ground and +5 volts. Only one pin, pin 1, should be at -9 volts. If others are at -9 volts, check for solder bridges. Turn the power OFF and insert the 8008 IC.

> The 5-volt and 9-volt LED indicators should light. If they do not this could indicate either a poor connection or a short in the wiring.

接着拨开关寄存器、按 LAH 和 LAL，看 HI、LO 的 LED 是否跟着变。不变查控制开关的连线；全亮不灭查 INTERRUPT/JAM 开关。然后往内存里写数再读回来：
> If it is not, check to be sure that the memory address advances each time the DEPOSIT or EXAMINE is actuated. Also check the connection from Write Out on the top of the Address/Manual module to the top of the Memory module. If data is still not being deposited, check the solder connections and jumpers on the Memory module.

最后装两段测试程序。第一段是跳回自己的死循环（104 000 000），第二段把寄存器加一送到输出端口 0：
> This short program is used to test the operation of the microprocessor.

> If the program does not run turn off the power and check the connections to the CPU module and be sure that all components and wires are soldered through the board on both sides.

> The next program will test the computer in a more dynamic mode. It will increment the contents of a register and will then display it on the LED output for output port 0.

> The computer should now be counting or incrementing the output port 0, making it look like a binary counter.

第二段程序的清单在 S2 第 9 页，标题 `REGISTER INCREMENT TEST PROGRAM`，19 个字节，全在 0 页。泰特斯自己的回忆也对得上（S3）：
> Then I recall running a simple test that incremented a register in the 8008 and put out the binary bit pattern to an output port.

这和 `docs/brief.md` 第 3 节“他的第一个程序是把寄存器加一再送到输出端口”一致。程序清单本身属于“8008 与电传”那个主题。

### 6.2 实际动手的人怎么说

Ritter（S7），1974 年秋在得州大学奥斯汀分校读工程三年级：
> The Mark-8 was not a kit.

> The original double-sided PC-boards did not have plated through holes, and often expected the IC or socket pins to connect between runs on the top and bottom. Using sockets would have been tricky, because they had to be soldered both on the top and the bottom of the board, and then the top joint could not be inspected easily. So I did not use sockets, except for the 8008 itself.

> Of course I also had to design and build the power supplies and interface a keyboard and, very soon, a teletype.

> When first built and powered, naturally the computer did not work. I had to trace down various errors (often, shorted connections between IC pins), and replace a few bad parts. But by October 1974 the computer did work.

> To the right we see the two power supplies, one each for +5 volts and -9 volts. These were linear supplies based on 723 regulator chips, and they got hot.

> I had a lot of switch dirty contact problems.

> Instead of using a backplane, I just wired the boards together with tinned bus wire.

绕接：Ritter 的 Mark-8 主板是焊的。绕接只出现在两处附加的东西上：2102 内存板用了 Molex 绕接插座引脚，磁芯 ROM 用了一块二手绕接板。原刊和资料包的做法是焊接。

泰特斯的样机（S3），不是 Mark-8 套件的做法，但是一个有用的对照：
> My prototype of the entire computer was wired point to point using Veroboard.

> I plugged in the power supply and the computer worked the first time.

> I did have one bent pin on an IC that causes a problem, but I quickly found the pin, which was rubbing against an adjacent pin and causing a short.

### 6.3 最常见的故障

没有统计，只有几条当事人的话，按来源列出：

1. **焊桥和 IC 引脚之间的短路。** 手册的检查步骤专门为它设计（别的脚出现 −9 V 就查焊桥）；Ritter 说他的错多数是 `shorted connections between IC pins`；泰特斯的样机也是一根弯脚碰到邻脚。
2. **该焊两面的地方只焊了一面。** 手册反复叮嘱；程序不跑时的第一条指示是查元件和线是否两面都焊透了。
3. **坏元件。** Ritter 用的是处理品芯片，`the surplus chips I had would die frequently`，换起来很费事。
4. **开关触点脏。** Ritter 的经验。
5. **资料包电路图里的错。** 泰特斯 2023 年说：
   > I apologize for any errors in the schematic diagrams in the Radio-Electronics booklet. It was my job to proofread them and obviously I must have missed a few connections.

   但泰特斯 1999 年又说过（S3）：
   > The computer worked flawlessly every time. It never received any criticism for a flawed design, circuit problems, and so on.

   > I never received one complaint that the Mark-8 wouldn't run.

   两句话时隔 24 年，前一句更具体。剧本里“板子通电没反应，逐项排查”符合 Ritter 和手册两方面的材料；至于错是不是出在图纸上，两种说法都有，我不下结论。bytecollector 上有一份 `Bugs.pdf`（Micro-8 通讯整理的已知错误清单），站点对我的 IP 返回 429，没能下载。

## 7. 没查清的问题

1. 手册和电路板套装各卖出了多少：泰特斯的版税推算（约 7500 本、约 400 套）和 Micro-8 通讯的“超过 2000 套板”差五倍，Wikipedia 又是另一个数，没有能定案的出处。
2. 1101 内存芯片 1974 年的单价：原刊和资料包没有；只搜到一条 1974 年 1 月广告的摘要（$3.25），打不开原件。Signetics 8263、8267 的单价也没查到。
3. CPU 时钟频率的赫兹数：只有 4 MHz 晶体、两相时钟、20 µs 一个周期、每秒 50,000 步，500 kHz 是我的推算。
4. 控制面板上普通开关的数目：OCR 作 `S1 thru Si l`，11 还是 12 分不清；16 这个总数来自 Ritter，第 16 个是不是电源开关是我的推测。
5. 面板上的电源指示灯是一个还是两个：零件表一个，检查步骤说 5 V 和 9 V 两个。
6. 资料包广告说 52 页，我拿到的扫描件 48 页，差在哪没查清。
7. oldcomputermuseum.com 的 Mark-8 页没打开：猜测的 `mark8.html` 返回 404，首页的链接里没有含 mark 的。
8. bytecollector 的 `Bugs.pdf`、`Mark_8_connection_info.pdf` 和带 OCR 的资料包扫描件没下载到：站点对我的 IP 一直返回 429。
9. 资料包电路图的错误清单（哪些图错在哪）没有拿到。
10. 电传接口板：1974 年的 Mark-8 制作者有没有现成的电路或商品板，不在原刊和资料包里，我没有另外去查。归“8008 与电传”主题。

## 8. 抓取和检索记录（37 次）

| # | 做法 | 结果 |
|---|---|---|
| 1 | WebFetch Wikipedia Mark-8 | 失败，ECONNRESET |
| 2 | webReader Wikipedia | 成功 |
| 3 | webReader oldcomputermuseum.com/mark8.html | 失败 |
| 4 | webReader ciphersbyritter.com/MARK8/MARK8.HTM | 成功 |
| 5 | webReader bytecollector.com/m8_docs.htm | 成功 |
| 6、7 | curl HEAD worldradiohistory 1974-07 PDF（重复了一次） | 403 |
| 8 | curl GET 同上 | 403，存下的是拦截页，已删 |
| 9 | WebSearch oldcomputermuseum Mark-8 | 没给出站内链接 |
| 10 | curl GET worldradiohistory 索引页 | 403 |
| 11 | curl GET bytecollector m8_docs.htm | 429 |
| 12 | WebSearch archive.org 上的 1974-07 期 | 确认了 worldradiohistory 的地址 |
| 13 | webReader worldradiohistory 1974-07 PDF | 成功，整期 OCR（S1） |
| 14 | webReader mark-8.com | 成功 |
| 15 | webReader Hackaday 2023 | 成功 |
| 16 | curl CHM 档案 PCC Vol.3 No.4 PDF | 成功（S6） |
| 17 | curl bytecollector m8_docs.htm | 429 |
| 18 | WebSearch Virginia Tech 1998 文章 | 得到地址 |
| 19 | webReader archive.vtmag.vt.edu/sum98/feature2.html | 成功（S4） |
| 20 到 22 | curl oldcomputermuseum mark8.html 三种写法 | 都是 404 |
| 23 | curl oldcomputermuseum 首页 | 200，链接里没有 mark |
| 24 | curl bytecollector m8_docs.htm | 429 |
| 25 | webReader bytecollector m8_docs.htm | 成功，但不返回链接地址 |
| 26、27 | curl CHM 时间线（重复了一次） | 成功（S8） |
| 28 到 30 | 后台重试 bytecollector m8_docs.htm 三次 | 429，已停掉 |
| 31 | WebSearch 前面板开关 | 指到 8008chron.com/mark8.pdf |
| 32 | curl 8008chron.com/mark8.pdf | 成功（S2） |
| 33 | WebSearch 销量 | 指到泰特斯的回忆录 |
| 34 | WebSearch 1101 价格 | 只有搜索摘要 |
| 35 | webReader bytecollector JonTitusStory.PDF | 成功（S3） |
| 36、37 | curl limpreur.info 上的 1974-01 Popular Electronics（我重复发了一次） | 连接失败 |

第 7、27、36、37 是我自己发重的，白费了 4 次。
