"""Собрать автономную HTML-памятку из текста и текущих исходников.

Запуск из любой папки: python3 docs/build-guide.py
Используется только стандартная библиотека Python.
"""
from pathlib import Path
import html
import re
from urllib.parse import quote

docs = Path(__file__).resolve().parent
repo = docs.parent
source = (docs / 'Объяснение-кода.md').read_text(encoding='utf-8')

def inline(value):
    # Сначала изолируем код, чтобы символы < и > оставались текстом.
    parts = re.split(r'(`[^`]+`)', value)
    result = []
    for part in parts:
        if part.startswith('`') and part.endswith('`'):
            result.append('<code>' + html.escape(part[1:-1]) + '</code>')
        else:
            part = html.escape(part)
            part = re.sub(r'\*\*(.+?)\*\*', r'<strong>\1</strong>', part)
            def link(match):
                label, target = match.group(1), html.unescape(match.group(2))
                if target.startswith('../'):
                    path = target[3:]
                    kind = 'blob' if Path(path).suffix else 'tree'
                    target = 'https://github.com/RadRazel/game_zooDirector/' + kind + '/main/' + quote(path)
                return '<a href="' + html.escape(target, quote=True) + '">' + label + '</a>'
            part = re.sub(r'\[([^\]]+)\]\(([^)]+)\)', link, part)
            result.append(part)
    return ''.join(result)

lines = source.splitlines()
content = []
navigation = []
section = False
i = 0
while i < len(lines):
    line = lines[i]
    if not line.strip():
        i += 1
        continue
    if line.startswith('```'):
        block = []
        i += 1
        while i < len(lines) and not lines[i].startswith('```'):
            block.append(lines[i]); i += 1
        content.append('<pre><code>' + html.escape('\n'.join(block)) + '</code></pre>')
        i += 1
        continue
    heading = re.match(r'^(#{1,3}) (.+)$', line)
    if heading:
        level, title = len(heading[1]), heading[2]
        if level == 2:
            if section: content.append('</section>')
            identifier = 'section-' + str(len(navigation) + 1)
            navigation.append((identifier, title))
            content.append('<section id="' + identifier + '">')
            section = True
        content.append(f'<h{level}>' + inline(title) + f'</h{level}>')
        i += 1
        continue
    if line.startswith('|'):
        rows = []
        while i < len(lines) and lines[i].startswith('|'):
            # Защищаем || внутри кодовых фрагментов таблицы.
            row = lines[i].replace('`||`', '`OR_OPERATOR`')
            if not re.match(r'^\|[\s:|\-]+\|$', row):
                rows.append([c.strip().replace('OR_OPERATOR', '||') for c in row.strip('|').split('|')])
            i += 1
        content.append('<div class="table-wrap"><table>')
        for index, cells in enumerate(rows):
            cell_tag = 'th' if index == 0 else 'td'
            content.append('<tr>' + ''.join(f'<{cell_tag}>' + inline(c) + f'</{cell_tag}>' for c in cells) + '</tr>')
        content.append('</table></div>')
        continue
    if re.match(r'^\d+\. ', line):
        content.append('<ol>')
        while i < len(lines) and re.match(r'^\d+\. ', lines[i]):
            content.append('<li>' + inline(re.sub(r'^\d+\. ', '', lines[i])) + '</li>'); i += 1
        content.append('</ol>')
        continue
    paragraph = []
    while i < len(lines) and lines[i].strip() and not lines[i].startswith(('#', '|', '```')):
        paragraph.append(lines[i]); i += 1
    content.append('<p>' + inline(' '.join(paragraph)) + '</p>')

if section: content.append('</section>')
paths = [repo / 'ZooDirector' / name for name in ['Program.cs', 'MainWindow.cs', 'AnimalMotion.cs', 'ZooDirector.csproj']]
paths += sorted((repo / 'ZooDirector' / 'Model').glob('*.cs'))
paths += [repo / 'ZooDirector' / name for name in ['Info.plist', 'Entitlements.plist', 'package-mac.sh']]
line_count = 0
for path in paths:
    name = str(path.relative_to(repo))
    identifier = 'file-' + str(len(navigation))
    navigation.append((identifier, name))
    content.append(f'<section class="source-section" id="{identifier}"><h2>{html.escape(name)}</h2>')
    content.append('<p>Точная копия текущего файла. Номер слева ведёт к соответствующей строке на GitHub.</p><details><summary>Открыть код с номерами строк</summary><div class="source">')
    for number, code in enumerate(path.read_text(encoding='utf-8-sig').splitlines(), 1):
        link = 'https://github.com/RadRazel/game_zooDirector/blob/main/' + quote(name) + '#L' + str(number)
        content.append(f'<div class="code-line"><a class="line-number" href="{link}">{number}</a><code>{html.escape(code) or " "}</code></div>')
        line_count += 1
    content.append('</div></details></section>')

style = '''
:root{color-scheme:light;font-family:system-ui,-apple-system,Segoe UI,sans-serif;color:#23372b;background:#f5f3ed}
*{box-sizing:border-box}body{margin:0;font-size:17px;line-height:1.7}aside{position:fixed;inset:0 auto 0 0;width:255px;background:#e5ebdf;padding:24px 16px;overflow:auto}
aside b{display:block;font-size:19px;margin-bottom:16px}nav a{display:block;color:#294633;font-size:13px;line-height:1.4;padding:7px;border-radius:6px;text-decoration:none}nav a:hover{background:#cfdcc9}
main{margin-left:255px;padding:36px 48px 100px;max-width:1300px}.tools{position:sticky;top:0;background:#f5f3edf5;padding:12px 0;z-index:2;display:flex;gap:10px;flex-wrap:wrap}
input{font:inherit;min-width:220px;flex:1;padding:9px;border:1px solid #adb9a8;border-radius:8px}button{font:inherit;border:0;border-radius:8px;background:#315d42;color:white;padding:9px 14px;cursor:pointer}
h1{font-size:36px;line-height:1.2;margin:24px 0}h2{font-size:26px;line-height:1.35;padding-top:12px}h3{font-size:20px}section{scroll-margin-top:90px;padding-bottom:20px;border-bottom:1px solid #d9ddcf}
p,li{max-width:920px}li{margin-bottom:10px}code{font:14px/1.6 ui-monospace,Menlo,Consolas,monospace;background:#e8eadd;padding:2px 5px;border-radius:4px;overflow-wrap:anywhere}
pre{background:#e8eadd;padding:18px;border-radius:12px;white-space:pre-wrap;overflow-wrap:anywhere}pre code{padding:0}.table-wrap{overflow-x:auto}table{width:100%;border-collapse:collapse;font-size:15px;margin:20px 0;background:#fffdf8}th{text-align:left;background:#e1e8d8}td,th{padding:13px;vertical-align:top;border:1px solid #d4dbc8}th:first-child,td:first-child{min-width:130px}
a{color:#285f43}summary{cursor:pointer;padding:12px;background:#e1e8d8;border-radius:8px}.source{background:#fcfcf8;padding:14px 0;overflow-x:auto}.code-line{display:grid;grid-template-columns:50px 1fr;align-items:start}.code-line code{white-space:pre-wrap;background:none;padding:0 10px;min-width:0}.line-number{color:#788575;text-align:right;padding-right:10px;font:12px/1.85 monospace;text-decoration:none;user-select:none}.code-line:hover{background:#eaf0e0}
[hidden]{display:none!important}.hint{font-size:13px;color:#5c6c5b}
@media(max-width:900px){aside{position:static;width:auto;max-height:200px}main{margin-left:0;padding:20px}h1{font-size:28px}}
@media print{aside,.tools{display:none}main{margin:0;padding:0;max-width:none}body{font-size:11pt;background:white}h1{font-size:24pt}h2{font-size:17pt}td,th{padding:6px}tr,pre{break-inside:avoid}section{scroll-margin:0}.source-section{break-before:page}.line-number{color:#555}.code-line code{font-size:8pt}}
'''
script = '''
const search=document.querySelector('#search');
search.addEventListener('input',()=>{const q=search.value.toLocaleLowerCase('ru').trim();document.querySelectorAll('section').forEach(s=>{s.hidden=!!q&&!s.textContent.toLocaleLowerCase('ru').includes(q)});});
document.querySelector('#reset').onclick=()=>{search.value='';search.dispatchEvent(new Event('input'));};
document.querySelector('#print').onclick=()=>window.print();
document.querySelectorAll('nav a').forEach(a=>a.addEventListener('click',()=>{search.value='';search.dispatchEvent(new Event('input'));}));
let previousOpen=[];
window.addEventListener('beforeprint',()=>{previousOpen=[...document.querySelectorAll('details')].map(d=>d.open);document.querySelectorAll('details').forEach(d=>d.open=true);});
window.addEventListener('afterprint',()=>document.querySelectorAll('details').forEach((d,i)=>d.open=previousOpen[i]));
'''
navigation_html = ''.join(f'<a href="#{identifier}">{html.escape(title)}</a>' for identifier, title in navigation)
document = '<!doctype html><html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Разбор кода Директора зоопарка 2.1</title><style>' + style + '</style></head><body><aside><b>Код игры 2.1</b><nav>' + navigation_html + '</nav></aside><main><div class="tools"><input id="search" type="search" aria-label="Поиск по памятке" placeholder="Найти this, abstract, FeedAll…"><button id="reset">Все разделы</button><button id="print">Печать / PDF</button></div><p class="hint">Автономная памятка · работает без интернета · исходники встроены в файл</p>' + ''.join(content) + '</main><script>' + script + '</script></body></html>'
(docs / 'Объяснение-кода.html').write_text(document, encoding='utf-8')
print(f'HTML готов: {len(paths)} исходных файлов, {line_count} строк, {len(navigation)} разделов.')
