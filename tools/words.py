"""The words the player reads, for translating (RSG-T318). Run from anywhere:

  python tools/words.py list OUT.json            every key, with where it is shown, who says it and how long it may be
  python tools/words.py check es [fr ko]         a table in Assets/Resources/Words against the keys: missing, extra, {0} lost, too long
  python tools/words.py todo es OUT.json         only the keys the table lacks

--root DIR is the checkout (else the one this file is in); --over DIR is a folder of changed files laid over it.
A key is the English in the code or in campaign.json. The game does the same as bare() here: "STAGE 14" is looked up as "STAGE {0}".
"""
import argparse, collections, glob, json, os, re, sys

LANGS = {'es': 'Spanish', 'fr': 'French', 'ko': 'Korean'}
HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 'Assets/Scripts/'

# How many letters go in a place before the text is set smaller, and the most there may be.
ROOM = {
    'menu row': 24, 'menu row value': 24, 'menu heading': 30, 'menu text': 80, 'menu note': 130, 'key hint': 34, 'controls table': 24, 'credits': 60,
    'stage name': 32, 'boss name': 34, 'campaign name': 28, 'region name': 32, 'banner title': 26, 'banner line': 84, 'pop-up': 14,
    'in flight': 34, 'speaker name': 24, 'stage place': 190, 'campaign summary': 560,
}
WHERE = {
    'menu row': 'a line in a menu, chosen with the arrows', 'menu row value': 'the setting at the right end of a menu line',
    'menu heading': 'the big heading of a menu page', 'menu text': 'plain text on a menu page', 'menu note': 'a sentence beside or under a menu, on several lines', 'key hint': 'small, at the bottom of the menus: the key, two spaces, what it does',
    'controls table': 'a cell of the table on the Controls page', 'credits': 'the Credits page', 'stage name': 'the banner as a stage begins, the corner of the screen, the lists of stages',
    'boss name': 'the WARNING banner, over the health bar, the stage list', 'campaign name': 'the list of campaigns and the heading of its stages',
    'region name': 'beside the list of campaigns', 'banner title': 'big, in the middle of the screen in flight', 'banner line': 'one line in the middle of the screen in flight, read in about two seconds',
    'pop-up': 'a word floating up from something for under a second', 'in flight': 'small, on the screen in flight', 'speaker name': 'over the words on the radio panel',
    'stage place': 'a sentence or two beside the list of stages', 'campaign summary': 'a paragraph beside the list of campaigns', 'radio': 'the radio panel, typed out as it is heard',
}
NOTES = {
    'Load': 'verb: load a saved game', 'Back': 'to the page before', 'Keep it': 'do not erase the save: the other choice is "Start again"', 'Start again': 'erase this save and begin a new game',
    'Empty': 'a save slot with nothing in it', 'Save {0}': 'noun: a saved game, 1 to 3', 'SAVE {0}': 'noun: a saved game, 1 to 3', 'Effects': 'volume of the sound effects', 'Radio': 'volume of the voices on the radio',
    'Frame rate|Screen': 'the frame rate is whatever the screen has', 'Hold frame rate': 'a switch: draw less when frames come late', 'Show FPS': 'a switch; keep FPS', 'Quality': 'graphics quality: Low, Medium, High, Ultra, Custom, Auto Detect',
    'Sharpness': 'the resolution the picture is drawn at', 'Props': 'how many small things stand about (crates, cables, wreckage)', 'Light shafts': 'beams of light in dusty air', 'Glow': 'bloom', 'Custom': 'quality set by the player',
    'Auto': 'language: whatever the computer uses; followed by the language in brackets', 'On': 'a switch', 'Off': 'a switch', 'Fire': 'shoot', 'Orbit the ring': 'fly round the ring the ship is tied to', 'Barrel roll': 'the dodge',
    'Insert coin': 'as in an arcade: gives one more ship', 'Hold to orbit': 'touch screens: keep a finger down to steer', 'Swipe across to roll': 'touch screens', 'Automatic': 'the gun fires by itself',
    'SHIP LOST': 'the run is over: every ship lost', 'THE THREAD IS TIED': 'the end of the game: the loose thread of the story is tied', 'CORE EXPOSED': "the boss's weak point is open: shoot now", 'WARNING': 'a boss comes',
    'BONUS RUN': 'a round where nothing can hurt you', 'PERFECT': 'every target hit', 'RING {0} OF {1}  -  EXTRA SHIP': 'a ring flown through', 'CREDIT {0}  -  EXTRA SHIP': 'a coin was put in', 'TWIN LASER': 'the gun after an upgrade', 'PLASMA': 'the best gun',
    'None yet': 'no best score in this stage', 'Off the line': 'missed the ring to one side', 'Too early': 'reached the ring before it opened', 'Too late': 'reached the ring after it shut',
}
VOICES_NOTE = 'Where a language marks it: Varga and Commander Mara Holt are women; Dray, Aren Holt (MERIDIAN, UNKNOWN SIGNAL) are men. Officers speak formally (usted, vous, Korean formal military style). Only the mimic OUTER RELAY? is familiar.'

GLOSSARY = {
    'never translated, Latin letters in every language': ['STAR GYRE', 'KESTREL (the ship you fly; also what others call its pilot on the radio: "Kestrel")', 'MERIDIAN', 'CORMORANT', 'ARDENT', 'DAUNTLESS', 'MindAttic', 'Claude', 'Anthropic', 'Midjourney', 'Ebal Studios', 'Unity', 'FFT-Ocean', 'StableFluids', 'Rajdhani', 'IBM Plex Sans KR', 'SIL Open Font License', 'MIT', 'VSync', 'FPS'],
    'people: as they are in Spanish and French, in Hangul in Korean': {'Ines Varga': '이네스 바르가', 'Mara Holt': '마라 홀트', 'Aren Holt': '아렌 홀트', 'Tobias Dray': '토비아스 드레이', 'Osk': '오스크', 'Ide': '이데', 'Roon': '룬', 'Wick': '윅', 'Merrow': '메로'},
    'the same word everywhere': {
        'Outer Relay': {'what': "Holt's station, the last on the edge", 'es': 'Relé Exterior', 'fr': 'Relais Extérieur', 'ko': '외곽 중계소'},
        'the lane': {'what': 'the great spiral everything falls down', 'es': 'la ruta', 'fr': 'la voie', 'ko': '항로'},
        'the recall': {'what': 'the signal that calls every ship home; the order Holt never cancelled', 'es': 'la llamada de retorno', 'fr': 'le rappel', 'ko': '귀환 명령'},
        'The Unraveling': {'what': 'the last boss, child of Entropy', 'es': 'el Deshilachado', 'fr': "l'Effilocheur", 'ko': '풀어헤치는 자'},
        'the Loose Thread': {'what': 'its name among sailors and salvagers', 'es': 'el Hilo Suelto', 'fr': 'le Fil Lâche', 'ko': '풀린 실'},
        'Heir to the Ash': {'what': 'its name among the Called', 'es': 'Heredero de la Ceniza', 'fr': 'Héritier des Cendres', 'ko': '재의 계승자'},
        'the Second Undoing': {'what': 'another of its names', 'es': 'la Segunda Disolución', 'fr': 'la Seconde Dissolution', 'ko': '두 번째 해체'},
        'the Untier of Knots': {'what': 'its name in Lastlight', 'es': 'el Desatador de Nudos', 'fr': 'le Dénoueur', 'ko': '매듭을 푸는 자'},
        'Chimera': {'what': 'a ship and a living thing made one', 'es': 'Quimera', 'fr': 'Chimère', 'ko': '키메라'},
        'the Called': {'what': 'the cult that worships the signal', 'es': 'los Llamados', 'fr': 'les Appelés', 'ko': '부름받은 자들'},
        'the Shepherd': {'what': 'their leader', 'es': 'el Pastor', 'fr': 'le Berger', 'ko': '목자'},
        'the Cordon': {'what': 'a private blockade fleet', 'es': 'el Cordón', 'fr': 'le Cordon', 'ko': '코르돈'},
        'Hask Dominion / Concord': {'what': 'the two fleets at war', 'es': 'Dominio Hask / Concordia', 'fr': 'Dominion Hask / Concorde', 'ko': '하스크 자치령 / 콩코드'},
        'Lastlight': {'what': 'the city at the lip of the hole', 'es': 'Última Luz', 'fr': 'Dernière-Lueur', 'ko': '라스트라이트'},
        'the surge': {'what': 'the daily pull, at 0600', 'es': 'el tirón', 'fr': 'la poussée', 'ko': '급류'},
        'core': {'what': "a boss's weak point", 'es': 'núcleo', 'fr': 'noyau', 'ko': '코어'},
        'roll': {'what': "the ship's dodge", 'es': 'tonel, girar', 'fr': 'tonneau', 'ko': '롤'},
        'stage / campaign / boss': {'what': 'the game\'s own parts', 'es': 'fase / campaña / jefe', 'fr': 'niveau / campagne / boss', 'ko': '스테이지 / 캠페인 / 보스'},
        'gap / span / shelf / wall': {'what': 'obstacles: one word each, as they come back in many hints', 'es': 'hueco / tramo / saliente / muro', 'fr': 'brèche / travée / corniche / mur', 'ko': '틈 / 교량 / 암반 / 벽'},
    },
    'how': [
        'The words for "the same word everywhere" are proposals: change one if you must, but then everywhere.',
        'Serious military science fiction. No jokes, no exclamation marks that are not in the English, short and hard. Radio is brief and professional.',
        'A key in CAPITALS: write the translation with ordinary capitals ("El frente de cristal", "Le front de verre"). The game sets it in capitals where it needs them, and uses it as you wrote it in the menus.',
        'THE MACHINE speaks in capitals, so its lines are treated the same way.' ,
        'Keep {0} and {1}; their order may change. One form for one and another for more: "{0} nivel||{0} niveles". In Korean avoid a particle straight after {0} that depends on its last sound.',
        'A key with a bar, "Frame rate|Screen", is the word Screen about the frame rate: translate only what is after the bar.',
        'Hints with " - " in the middle keep it, or a full stop: first what is coming, then what to do.',
        'French: a no-break space before : ; ? ! and inside « ». Korean: ordinary spaces only, words set apart as usual, since lines turn at them.',
        VOICES_NOTE,
    ],
}

# String literals in the two files of screens that nobody translates.
NOT_WORDS = {'FFmpeg', 'CC-BY: creativecommons.org/licenses/by/{0}.{1},  /by/{2}.{3}     CC{4}: creativecommons.org/publicdomain/zero/{5}.{6}', 'STAR GYRE', 'none', 'MindAttic', 'Ebal Studios', 'Unity', 'II', 'III', 'IV', 'VI', 'VII', 'VIII', 'IX', 'Esc', 'ISOBEL', 'KESTREL', 'LANNER', 'SAKER', 'HARRIER'}


class Source:
    def __init__(self, root, over): self.root, self.over = root, over
    def path(self, rel):
        for d in (self.over, self.root):
            if d and os.path.exists(os.path.join(d, rel)): return os.path.join(d, rel)
    def text(self, rel):
        with open(self.path(rel), encoding='utf-8-sig') as f: return f.read().replace('\r\n', '\n')
    def scripts(self):
        seen = set()
        for d in (self.over, self.root):
            if d:
                for p in glob.glob(os.path.join(d, S, '**', '*.cs'), recursive=True): seen.add(os.path.relpath(p, d).replace('\\', '/'))
        return sorted(p for p in seen if '/Dev/' not in p)


def uncomment(s):
    """Comments gone, strings and line numbers kept."""
    return re.sub(r'("(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\\n])+\')|//[^\n]*|/\*.*?\*/', lambda m: m.group(1) or '\n' * m.group(0).count('\n'), s, flags=re.S)


LIT = r'"(?:\\.|[^"\\\n])*"'
def said(lit): return json.loads(lit)
def worded(s): return sum(c.isalpha() for c in s) > 1


def bare(s):
    """As Words.Bare in the game: numbers become {0}, {1}."""
    n = iter(range(99))
    return s if '{' in s else re.sub(r'[0-9](?:[0-9]|,(?=[0-9]))*', lambda m: '{%d}' % next(n), s)


def arguments(s, at):
    """The arguments of the call whose bracket opens at s[at], as text."""
    out, depth, start, i = [], 0, at + 1, at
    while i < len(s):
        c = s[i]
        if c == '"': i = re.compile(LIT).match(s, i).end(); continue
        if c == "'": i = s.index("'", i + 2) + 1; continue
        if c in '([{': depth += 1
        elif c in ')]}':
            depth -= 1
            if depth == 0: return out + [s[start:i]]
        elif c == ',' and depth == 1: out.append(s[start:i]); start = i + 1
        i += 1
    raise ValueError('no end to the call')


def split(s, marks):
    parts, depth, start, i = [], 0, 0, 0
    while i < len(s):
        if s[i] == '"': i = re.compile(LIT).match(s, i).end(); continue
        if s[i] in '([{': depth += 1
        elif s[i] in ')]}': depth -= 1
        elif depth == 0 and s[i] in marks: parts.append(s[start:i]); start = i + 1
        i += 1
    return parts + [s[start:]]


def phrases(expr):
    """Every text an argument can come to: "A" : "B" gives both, "RING " + n + " OF " gives RING {0} OF."""
    out = []
    for branch in split(expr.strip(), '?:'):
        branch = branch.strip()
        if branch.startswith('(') and branch.endswith(')'): out += phrases(branch[1:-1]); continue
        parts, n, text = split(branch, '+'), 0, ''
        if not any(re.fullmatch(LIT, p.strip()) for p in parts): continue
        for p in parts:
            if re.fullmatch(LIT, p.strip()): text += said(p.strip())
            else: text += '{%d}' % n; n += 1
        out.append(text)
    return [bare(t) for t in out if worded(re.sub(r'\{\d\}', '', t))]


def keys(src):
    found = collections.OrderedDict()
    def add(key, kind, where, **more):
        if not key: return
        k = found.get(key)
        if k is None:
            most = ROOM.get(kind)
            k = found[key] = {'key': key, 'kind': kind, 'shown': WHERE[kind], 'where': [], 'max': most or max(24, round(len(key) * 1.4) + 6)}
            k['maxKo'] = max(10, round(k['max'] * 0.7))
            if key in NOTES: k['note'] = NOTES[key]
            k.update(more)
        elif k['kind'] == 'banner line' and kind in ('stage name', 'boss name'):       # a title that the code has too
            k.update(kind=kind, shown=WHERE[kind], max=ROOM[kind], maxKo=round(ROOM[kind] * 0.7), **more)
        elif ROOM.get(kind, 999) < k['max']: k['max'] = ROOM[kind]; k['maxKo'] = max(10, round(k['max'] * 0.7))
        if where not in k['where'] and len(k['where']) < 6: k['where'].append(where)

    # ---- the screens: every string in Menu.cs and Hud.cs, by the page it is on
    menu = uncomment(src.text(S + 'UI/Menu.cs'))
    menu = menu[menu.index('Item Add(string label'):]
    menu = re.sub(r'static string (Roman|Tidy)\(.*?\n', '\n', menu)
    part, page = '', ''
    for line in menu.split('\n'):
        for name in ('string Heading(', 'string Sub(', 'void Detail(', 'void Foot(', 'void Fill()', 'void Switch('):
            if name in line: part, page = name.split()[1].split('(')[0], ''
        m = re.findall(r'case Page\.(\w+)', line)
        if m: page = m[-1]
        for m in re.finditer(LIT, line):
            t = said(m.group(0))
            if re.match(r'\s*\+ [^"]', line[m.end():]) and t.endswith(' '): t += '{0}'
            t = t if '|' in t else bare(t)
            if t.strip() in NOT_WORDS or not worded(re.sub(r'\{\d\}', '', t)): continue
            kind = 'menu heading' if part == 'Heading' else 'key hint' if part == 'Foot' and '  ' in t else 'controls table' if part == 'Detail' and page == 'Controls' else 'credits' if part == 'Detail' and page == 'Credits' \
                else 'menu text' if part in ('Sub', 'Detail', 'Foot') else 'menu row value' if part == 'Switch' or t in ('Empty', 'Stage {0}', 'Frame rate|Screen') else 'menu row'
            add(t, kind, 'menu: ' + (page or part))
    # The rendezvous and the map of the way down (RSG-T193): their pages, what is sold, and the forks.
    for rel, page in (('UI/Menu.Voyage.cs', 'rendezvous and route'), ('Flow/Loadout.cs', 'rendezvous'), ('Flow/Route.cs', 'route'),
                      ('UI/Menu.Controls.cs', 'controls')):
        text = re.sub(r'Family = ' + LIT, '', uncomment(src.text(S + rel)))
        for m in re.finditer(LIT, text):
            t = said(m.group(0))
            if t in NOT_WORDS or not worded(re.sub(r'\{\d\}', '', t)): continue
            add(bare(t), 'menu note' if t.endswith('.') else 'menu row', 'menu: ' + page)
    # What keys and buttons are called, and what the page says of a choice it can't take (RSG-T339).
    keys = uncomment(src.text(S + 'Core/Controls.cs'))
    for m in re.findall(r'Words\.Of\((' + LIT + r')\)|Refused = (' + LIT + ')', keys): add(bare(said(m[0] or m[-1])), 'menu text', 'menu: controls')
    for t in ('D-pad {0}', 'Left stick {0}', 'Right stick {0}', 'up', 'down', 'left', 'right'): add(t, 'menu text', 'menu: controls')
    quality = uncomment(src.text(S + 'Core/Quality.cs'))
    names = [said(x) for x in re.findall(LIT, re.search(r'names = \{(.*?)\}', quality).group(1))]
    for n in names: add(n, 'menu row value', 'menu: Graphics, Quality', note='graphics quality')
    for n in names[:4]: add('Auto Detect (%s)' % n, 'menu row value', 'menu: Graphics, Quality', note='quality found by itself, and what it found')
    add('Auto', 'menu row value', 'menu: Options, Language')
    hud = uncomment(src.text(S + 'UI/Hud.cs'))
    for m in re.finditer(LIT, hud):
        t = said(m.group(0))
        if worded(t) and t not in NOT_WORDS and t != 'WARNING': add(bare(t), 'in flight', 'in flight')

    # ---- banners, in the order they are flown
    calls = re.compile(r'\b(BannerStep|ShowBanner|GoldRun|Breather|BossFight|AwardShip)\(')
    for rel in src.scripts():
        text = uncomment(src.text(rel))
        name = rel[len(S):]
        for m in calls.finditer(text):
            before = text[:m.start()]
            line = before.count('\n') + 1
            if re.search(r'(void|IEnumerator|public) $', before): continue
            stage = re.findall(r'\bOpen\((\d+)|Subtitle = "Stage (\d+)"', before)
            at = name + ':' + str(line) + (' (stage %s)' % (stage[-1][0] or stage[-1][1]) if stage else '')
            args = arguments(text, m.end() - 1)
            two = m.group(1) in ('BannerStep', 'ShowBanner')
            for i, a in enumerate(args[:2] if two else args):
                for t in phrases(a): add(t, 'banner title' if two and i == 0 else 'banner line', at)
        for m in re.finditer(r'override string Title => (' + LIT + ')', text): add(said(m.group(1)), 'boss name', name)
        for m in re.finditer(r'new LevelDef\s*\{\s*Name = (' + LIT + ')', text): add(said(m.group(1)), 'stage name', name)
        for m in re.finditer(r'string WeaponName => ([^;]*);', text):
            for t in phrases(m.group(1)): add(t, 'banner line', name)
        # What the voice in the array says, and the lost ones' pop-ups.
        for m in re.finditer(r'string\[\] (Learned|Words) = \{(.*?)\};', text, re.S):
            for x in re.findall(LIT, m.group(2)): add(said(x), 'banner line' if m.group(1) == 'Learned' else 'pop-up', name, note="a voice that imitates people the pilot knows")
        for m in re.finditer(r'static string Words\(.*?\n        \}', text, re.S):
            for x in re.findall(LIT, m.group(0)): add(said(x), 'banner line', name, note="stage 40: the mimic, in Holt's voice, says where it is safe; half the time it lies. Familiar, warm.")

    # ---- the script
    script = json.loads(src.text('Assets/Resources/Story/campaign.json'))
    who = {s['id']: s for s in script['speakers']}
    for s in script['speakers']: add(s['name'], 'speaker name', 'radio', note=s['role'])
    for a in script['acts']:
        at = 'campaign %d' % a['number']
        add(a['title'], 'campaign name', at); add(a['region'], 'region name', at); add(a['summary'], 'campaign summary', at)
    for st in script['stages']:
        at = 'stage %d, %s' % (st['number'], st['title'])
        add(st['title'], 'stage name', at); add(st['place'], 'stage place', at)
        if st.get('boss'): add(st['boss']['name'], 'boss name', at, note=st['boss'].get('subtitle', ''))
        for l in st['lines']:
            sp = who.get(l['speaker'])
            if l['text'] and sp: add(l['text'], 'radio', at, speaker=sp['name'], id=sp['id'], cue=l['cue'])
    return list(found.values())


def table(src, lang):
    p = src.path('Assets/Resources/Words/%s.json' % lang)
    if not p: return {}
    twice = []
    def pairs(ps):
        n = collections.Counter(k for k, _ in ps); twice.extend(k for k in n if n[k] > 1); return dict(ps)
    with open(p, encoding='utf-8-sig') as f: t = json.load(f, object_pairs_hook=pairs)
    for k in twice: print('  twice    ', k)
    return t


def check(src, lang, all_keys):
    t, by = table(src, lang), {k['key']: k for k in all_keys}
    bad = 0
    missing = [k for k in by if not t.get(k)]
    glyphs = glyphs_of(src, lang)
    for k, v in t.items():
        say = []
        if not isinstance(v, str): print('  not text ', k); bad += 1; continue
        if k not in by: say.append('extra: no such key')
        for form in v.split('||'):
            if sorted(re.findall(r'\{\d\}', form)) != sorted(re.findall(r'\{\d\}', k)): say.append('{n} differ')
            if re.search(r'[{}]', re.sub(r'\{(\d|roll|fire|coin)\}', '', form)): say.append('stray bracket')
            most = by.get(k, {}).get('maxKo' if lang == 'ko' else 'max', 9999)
            if len(form) > most: say.append('too long: %d of %d' % (len(form), most))
        if '|' in k and '|' in v.replace('||', ''): say.append('only what is after the bar')
        if '<' in v or '>' in v: say.append('no < or >')
        if v != v.strip(): say.append('space at an end')
        if k.upper() == k and len(v) > 5 and v.upper() == v and v.lower() != v and v != k and lang != 'ko': say.append('write it in ordinary capitals')
        lost = {c for c in v + v.upper() if ord(c) > 32 and glyphs and ord(c) not in glyphs}
        if lost: say.append('not in the typeface: ' + ' '.join('%s U+%04X' % (c, ord(c)) for c in sorted(lost)))
        if say: bad += 1; print('  ' + '; '.join(dict.fromkeys(say)), '|', k[:70], '->', v[:90])
    kinds = collections.Counter(by[k]['kind'] for k in missing)
    print('%s: %d of %d keys, %d to look at, %d missing %s' % (lang, len(by) - len(missing), len(by), bad, len(missing), dict(kinds) if missing else ''))
    return bad


def glyphs_of(src, lang):
    try:
        try: from fontTools.ttLib import TTFont
        except ImportError:
            import site; sys.path.append(site.getusersitepackages()); from fontTools.ttLib import TTFont
        p = src.path('Assets/Resources/Fonts/' + ('GyreHangul-Regular.ttf' if lang == 'ko' else 'Rajdhani-Medium.ttf'))
        return set(TTFont(p).getBestCmap()) if p else None
    except ImportError: return None


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument('do', choices=['list', 'check', 'todo']); a.add_argument('rest', nargs='+'); a.add_argument('--root', default=HERE); a.add_argument('--over')
    o = a.parse_args()
    src = Source(o.root, o.over)
    ks = keys(src)
    if o.do == 'check': sys.exit(1 if sum(check(src, l, ks) for l in o.rest) else 0)
    out = o.rest[-1]
    if o.do == 'todo': t = table(src, o.rest[0]); ks = [k for k in ks if not t.get(k['key'])]
    words = sum(len(re.findall(r"[^\W\d_][\w'’-]*", k['key'].split('|')[-1])) for k in ks)
    kinds = collections.OrderedDict((k, v) for k, v in collections.Counter(k['kind'] for k in ks).most_common())
    with open(out, 'w', encoding='utf-8', newline='\n') as f:
        json.dump({'keys_total': len(ks), 'words_total': words, 'by_kind': kinds, 'table': 'Assets/Resources/Words/es.json, fr.json, ko.json: one flat object, "key": "translation"', 'glossary': GLOSSARY,
                   'max': 'letters, for Spanish and French; maxKo for Korean', 'keys': ks}, f, ensure_ascii=False, indent=1)
    print(len(ks), 'keys,', words, 'words:', dict(kinds))


if __name__ == '__main__': main()
