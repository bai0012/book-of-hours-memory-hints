"""Read-only inventory of the installed content. No game or save writes."""
import argparse
import collections
import hashlib
import json
from pathlib import Path


def load(path):
    raw = path.read_bytes()
    encoding = 'utf-16' if raw[:2] in (b'\xff\xfe', b'\xfe\xff') else 'utf-8-sig'
    source = raw.decode(encoding)
    # Newtonsoft accepts trailing commas. Strip only commas outside strings.
    chars, quoted, escaped = [], False, False
    for index, char in enumerate(source):
        if quoted:
            chars.append(char)
            if escaped:
                escaped = False
            elif char == '\\':
                escaped = True
            elif char == '"':
                quoted = False
        elif char == '"':
            quoted = True
            chars.append(char)
        elif char == ',' and source[index + 1:].lstrip().startswith(('}', ']')):
            continue
        else:
            chars.append(char)
    return json.loads(''.join(chars), strict=False)


def normalized(obj):
    return {k.lower(): v for k, v in obj.items()}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--game-dir', default=r'B:\SteamLibrary\steamapps\common\Book of Hours')
    parser.add_argument('--output', default='investigation/data-audit.json')
    args = parser.parse_args()
    root = Path(args.game_dir)
    core = root / 'bh_Data/StreamingAssets/bhcontent/core'
    elements, failures, duplicates = {}, [], []
    for path in sorted((core / 'elements').glob('*.json')):
        try:
            data = load(path)
        except (ValueError, UnicodeError) as error:
            failures.append({'file': path.name, 'error': str(error)})
            continue
        for raw in data.get('elements', []):
            element = normalized(raw)
            key = element.get('id', '')
            if key in elements:
                duplicates.append(key)
                elements[key].update(element)
            else:
                elements[key] = element
    def aspects(key, seen=frozenset()):
        if key in seen or key not in elements:
            return {}
        entry = elements[key]
        result = aspects(entry.get('inherits', ''), seen | {key})
        # Element.InheritFrom calls CombineAspects (addition).
        for name, value in entry.get('aspects', {}).items():
            result[name] = result.get(name, 0) + int(value)
        return result
    counts = collections.Counter()
    unusual, books = [], []
    for key, element in elements.items():
        if aspects(key).get('readable', 0) <= 0:
            continue
        triggers = element.get('xtriggers', {})
        reading = {k: v for k, v in triggers.items() if k.startswith('reading.') and not k.endswith('.intro')}
        if not reading:
            continue
        counts['readables_with_reading_triggers'] += 1
        if len(reading) > 1:
            counts['multiple_reading_channels'] += 1
        rewards = []
        for trigger, morphs in reading.items():
            if not isinstance(morphs, list):
                unusual.append([key, trigger, morphs])
                continue
            for morph in morphs:
                morph = normalized(morph)
                target = morph.get('id', '')
                target_aspects = aspects(target)
                counts['reading_effect_' + morph.get('morpheffect', 'transform')] += 1
                counts['chance_' + str(morph.get('chance', 100))] += 1
                counts['level_' + str(morph.get('level', 1))] += 1
                counts['target_is_memory' if target_aspects.get('memory', 0) > 0 else 'target_not_memory'] += 1
                if target_aspects.get('numen', 0) > 0:
                    counts['numen_rewards'] += 1
                rewards.append({'trigger': trigger, **morph, 'target_aspects': target_aspects})
        books.append({'id': key, 'rewards': rewards})
    managed = root / 'bh_Data/Managed'
    report = {
        'game_version': (root / 'version.txt').read_text().strip(),
        'assemblies_sha256': {name: hashlib.sha256((managed / name).read_bytes()).hexdigest()
                              for name in ['SecretHistories.Main.dll', 'SecretHistories.Enums.dll', 'Assembly-CSharp.dll']},
        'element_count': len(elements), 'counts': dict(counts),
        'parse_failures': failures, 'duplicate_ids': duplicates, 'unusual': unusual, 'books': books,
    }
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({k: v for k, v in report.items() if k != 'books'}, ensure_ascii=True, indent=2))


if __name__ == '__main__':
    main()
