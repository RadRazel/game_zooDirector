"""UML-схемы версии 2.1. Запуск: python3 docs/build-diagrams.py.

SVG создаётся без внешних библиотек. PNG экспортируется браузером из SVG.
"""
from pathlib import Path
from xml.etree.ElementTree import Element, SubElement, tostring
import textwrap

ROOT = Path(__file__).resolve().parent.parent

class Diagram:
    def __init__(self, width, height, title, subtitle):
        self.root = Element('svg', xmlns='http://www.w3.org/2000/svg', width=str(width), height=str(height), viewBox=f'0 0 {width} {height}')
        self.add('rect', width=width, height=height, fill='white')
        self.text(width/2, 48, title, 33, center=True, bold=True)
        self.text(width/2, 80, subtitle, 18, center=True)
        self.boxes = {}

    def add(self, tag, **attrs):
        return SubElement(self.root, tag, {k.replace('_','-'):str(v) for k,v in attrs.items()})

    def text(self, x, y, value, size=19, center=False, bold=False, italic=False):
        t = self.add('text', x=x, y=y, font_family='Times New Roman, Times, serif', font_size=size,
            text_anchor='middle' if center else 'start', font_weight='bold' if bold else 'normal', font_style='italic' if italic else 'normal', fill='#111')
        t.text = value

    def line(self, points, dashed=False, arrow=False):
        self.add('polyline', points=' '.join(f'{x},{y}' for x,y in points), fill='none', stroke='#222', stroke_width=2, stroke_dasharray='8,6' if dashed else 'none')
        if arrow:
            x,y = points[-1]; px,py = points[-2]
            if x != px:
                sign = 1 if x > px else -1
                self.line([(x-13*sign,y-7),(x,y),(x-13*sign,y+7)])
            else:
                sign = 1 if y > py else -1
                self.line([(x-7,y-13*sign),(x,y),(x+7,y-13*sign)])

    def box(self, name, x, y, w, fields=(), methods=(), stereotype='', size=19):
        prepared=[]
        max_chars=int((w-28)/(size*.49))
        for section in (fields,methods):
            rows=[]
            for item in section:
                value, abstract = item if isinstance(item,tuple) else (item,False)
                rows.extend((part,abstract) for part in textwrap.wrap(value, max_chars, break_long_words=False, break_on_hyphens=False, subsequent_indent='    '))
            prepared.append(rows)
        header=65 if stereotype else 45
        row_height=size+7
        h=header+sum(len(r)*row_height+16 for r in prepared if r)+10
        self.add('rect', x=x,y=y,width=w,height=h,fill='white',stroke='#222',stroke_width=2)
        self.add('rect', x=x+1,y=y+1,width=w-2,height=header-1,fill='#F2F4ED')
        self.text(x+w/2,y+29,name,24,center=True,bold=True,italic=stereotype=='abstract')
        if stereotype:self.text(x+w/2,y+53,'«'+stereotype+'»',17,center=True)
        yy=y+header
        for rows in prepared:
            if not rows:continue
            self.line([(x,yy),(x+w,yy)])
            yy+=8
            for value,abstract in rows:
                yy+=row_height
                self.text(x+14,yy-5,value,size,italic=abstract)
            yy+=8
        b={'x':x,'y':y,'w':w,'h':h,'right':x+w,'bottom':y+h,'cx':x+w/2}
        self.boxes[name]=b
        return b

    def inherit(self,parent,children,bar):
        x,y=parent['cx'],parent['bottom']
        self.add('polygon',points=f'{x},{y} {x-11},{y+20} {x+11},{y+20}',fill='white',stroke='#222',stroke_width=2)
        self.line([(x,y+20),(x,bar)])
        centers=[b['cx'] for b in children]
        self.line([(min(centers+[x]),bar),(max(centers+[x]),bar)])
        for b in children:self.line([(b['cx'],bar),(b['cx'],b['y'])])

    def note(self,x,y,lines):
        for i,line in enumerate(lines):self.text(x,y+i*27,line,18)

    def save(self,name):
        # Координаты проверяются до записи: блоки не пересекаются.
        boxes=list(self.boxes.values())
        for i,a in enumerate(boxes):
            for b in boxes[i+1:]:
                assert a['right'] <= b['x'] or b['right'] <= a['x'] or a['bottom'] <= b['y'] or b['bottom'] <= a['y'], (name,a,b)
        (ROOT/name).write_bytes(tostring(self.root,encoding='utf-8'))
        print(name, {k: int(v['bottom']) for k,v in self.boxes.items()})

d=Diagram(2180,1830,'Диаграмма классов «Директор зоопарка» — версия 2.1','Лист 1. Правила игры. Имена и типы соответствуют ZooDirector/Model.')
director=d.box('Директор',35,125,570,
 ['- name: string','+ Money: int { get; private set; }'],
 ['+ Директор(name: string, money: int, zoo: Зоопарк)','+ GetName(): string','+ BuyFood(food: Корм, amount: int): bool'])
zoo=d.box('Зоопарк',760,125,700,
 ['+ LastDay: int = 10 { const }','+ DaySeconds: int = 180 { const }','+ TargetSurvivors: int = 8 { const }',
 '- animals: List<Животное>','- foodStock: List<Корм>','- elapsedSeconds: double',
 '+ Animals: IReadOnlyList<Животное> { get }','+ FoodStock: IReadOnlyList<Корм> { get }',
 '+ Day: int { get; private set; }','+ SecondsLeft: int { get }','+ Finished: bool { get }','+ Won: bool { get }',
 '+ LastIncome: int { get; private set; }','+ HungerTicks: int { get; private set; }','+ DayEvent: string { get }','+ «event» DailyIncomeEarned: Action<int>?'],
 ['+ Зоопарк()','+ FeedAnimal(target: Животное, food: Корм): bool','+ FeedAll(): int','+ AdvanceTime(elapsed: TimeSpan): void','- AdvanceTo(destination: double): void','+ NextDay(): void','+ GetAverageSatiety(): double','+ GetAverageSatietyRatio(): double'], size=18)
animal=d.box('Животное',35,980,700,
 ['- name: string','# satiety: int','# maxSatiety: int { readonly }','+ IsFull: bool { get }','+ Name: string { get }','+ SatietyRatio: double { get }'],
 ['# Животное(name: string, maximum: int)',('+ Eat(food: Корм): bool',True),'# GainSatiety(gain: int): bool','+ GetSatiety(): int','+ DecreaseSatiety(): void','+ DecreaseSatiety(extra: int): void','+ ToString(): string { override }'],stereotype='abstract',size=18)
food=d.box('Корм',1370,1010,690,
 ['- basePrice: int { readonly }','+ Amount: int { get; private set; }','+ UnitPrice: int { get; private set; }'],
 ['# Корм(price: int)','+ UpdatePrice(percent: int): void',('+ NutritionFor(animal: Животное): int',True),'+ Add(amount: int): void','+ TakeOne(): bool','+ ToString(): string { override }'],stereotype='abstract',size=18)
animal_subs=[]
for x,name in zip((35,390,745),('Лев','Слон','Обезьяна')):
    animal_subs.append(d.box(name,x,1560,330,methods=[f'+ {name}(name: string)','+ Eat(food: Корм): bool { override }'],stereotype='sealed',size=16))
food_subs=[]
for x,name in zip((1100,1455,1810),('Мясо','Трава','Фрукты')):
    food_subs.append(d.box(name,x,1560,330,methods=[f'+ {name}()','+ NutritionFor(animal: Животное): int { override }'],stereotype='sealed',size=16))
d.line([(605,220),(760,220)],arrow=True);d.text(680,208,'zoo [1]',17,center=True)
d.line([(760,310),(605,310)],dashed=True,arrow=True);d.text(680,299,'событие дохода',16,center=True)
d.line([(760,700),(700,700),(700,895),(385,895),(385,980)],arrow=True)
d.text(405,925,'animals: 0..12',18)
d.line([(1460,700),(1715,700),(1715,1010)],arrow=True);d.text(1730,850,'foodStock: 3',18)
d.line([(735,1150),(1370,1150)],dashed=True,arrow=True);d.text(1050,1138,'Eat использует Корм',17,center=True)
d.line([(1370,1235),(735,1235)],dashed=True,arrow=True);d.text(1050,1223,'NutritionFor использует Животное',17,center=True)
d.inherit(animal,animal_subs,1515);d.inherit(food,food_subs,1515)
d.note(35,470,['Обозначения UML','+ открытое, - закрытое, # защищённое.','Пустой треугольник направлен к родителю.','Сплошная стрелка — ссылка на объект или коллекцию.','Пунктир — использование класса или обратный вызов.','Ссылка zoo показана линией вместо повторного поля.'])
d.note(1505,185,['Проверено по текущему коду версии 2.1.','День длится 180 секунд.','Сытость меняется на границах минут.','FeedAll возвращает число накормленных.','Директор подписан на DailyIncomeEarned.'])
d.note(35,1770,['Свойства с { get } вычисляются или доступны только для чтения. «override» — переопределение метода.', 'Классы окна, подтверждений и движения вынесены на лист 2. Стандартные типы .NET отдельными блоками не показаны.'])
d.save('zoo_class_diagram.svg')

u=Diagram(2100,2110,'Диаграмма классов «Директор зоопарка» — версия 2.1','Лист 2. Запуск, окно и движение. Имена соответствуют ZooDirector/*.cs.')
program=u.box('Program',35,125,450,methods=['+ Main(args: string[]): void { static }'],stereotype='internal, static',size=18)
app=u.box('ZooApp',680,125,800,methods=['+ Initialize(): void { override }','+ OnFrameworkInitializationCompleted(): void { override }'],stereotype='sealed',size=18)
application=u.box('Application',1710,125,350,stereotype='Avalonia',size=18)
window=u.box('Window',320,350,300,stereotype='Avalonia',size=18)
main=u.box('MainWindow',35,485,860,
 ['- zoo: Зоопарк','- director: Директор','- actors: Dictionary<Животное, AnimalActor>',
 '- quantities: Dictionary<Корм, decimal>','- selected: Животное?','- frame: DispatcherTimer','- watch: Stopwatch',
 '- previousTime: double','- running: bool','- confirmationOpen: bool','- gameContent: Control?','- overlay: Border?',
 '- atlas: Bitmap; scenery: Bitmap; sprites: IImage[]','- root: Grid; habitat: Canvas; sidebar: StackPanel',
 '- clock, budget, health, notice, dayEvent: TextBlock','- feedAll, nextDay: Button','- Ink, Green: IBrush { static, readonly }'],
 ['+ MainWindow()','- Asset(name: string): Uri { static }','- Text(text: string, size: double = 14, bold: bool = false): TextBlock { static }',
 '- Button(text: string): Button { static }','- Sprite(animal: Животное): IImage','- BuildGame(): void','- Hud(content: Control): Border { static }',
 '- ConfirmAction(title: string, description: string, yesText: string, action: Action): void','- ShowWelcome(): void','- ShowOverlay(content: Control): void',
 '- StartGame(): void','- Tick(): void','- UpdateHeader(): void','- Refresh(message: string): void','- PlaceActors(): void','- BuildSidebar(): void','- ShowResult(): void'],stereotype='sealed',size=18)
actor=u.box('AnimalActor',1120,600,940,
 ['+ Animal: Животное { get }','+ Button: Button { get }','+ Motion: AnimalMotion { get }','+ X: double { get }','+ Y: double { get }','- picture: Image; bar: ProgressBar; caption: TextBlock'],
 ['+ AnimalActor(animal: Животное, image: IImage, index: int)','+ Update(enabled: bool): void','+ Move(dt: double, all: IEnumerable<AnimalActor>): void'],stereotype='internal, sealed',size=18)
motion=u.box('AnimalMotion',1120,1240,940,
 ['- targetX, targetY, velocityX, velocityY: double','- sinceTurn: double','- rest: double','- speed: double { readonly }','+ X: double { get; private set; }','+ Y: double { get; private set; }','+ FacingLeft: bool { get; private set; }'],
 ['+ AnimalMotion(index: int)','- NewTarget(): void','+ Move(dt: double, others: IEnumerable<AnimalMotion>): void'],stereotype='sealed',size=18)
u.line([(485,205),(680,205)],dashed=True,arrow=True);u.text(580,193,'запускает',17,center=True)
u.line([(1480,175),(1688,175)])
u.add('polygon',points='1710,175 1688,164 1688,186',fill='white',stroke='#222',stroke_width=2)
u.line([(1080,app['bottom']),(1080,425),(665,425),(665,485)],dashed=True,arrow=True);u.text(1100,365,'создаёт окно',17)
u.inherit(window,[main],455)
u.line([(895,850),(1120,850)],arrow=True);u.text(1005,838,'actors: 0..12',17,center=True)
x,y=actor['cx'],actor['bottom']
u.add('polygon',points=f'{x},{y} {x-9},{y+12} {x},{y+24} {x+9},{y+12}',fill='#222',stroke='#222',stroke_width=2)
u.line([(x,y+24),(x,1240)]);u.text(x+15,y+50,'Motion [1]',18)
u.note(1120,1790,['AnimalActor показывает животное и хранит его движение.','AnimalMotion хранит координаты и выбирает маршрут.','frame.Tick вызывает MainWindow.Tick примерно раз в 40 мс.','Stopwatch измеряет реальное время для Зоопарк.AdvanceTime.','ConfirmAction приостанавливает игру до выбора игрока.'])
u.note(35,1970,['Зоопарк, Директор, Животное и Корм — см. лист 1. Члены базовых классов Avalonia не развёрнуты.', 'Однотипные поля элементов окна объединены в строки. Локальные функции Price и Dismiss находятся внутри методов и отдельными членами класса не являются.', 'Закрашенный ромб AnimalActor → AnimalMotion — владение созданным в конструкторе объектом движения.'])
u.save('zoo_interface_diagram.svg')
