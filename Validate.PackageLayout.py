"""Replay how Unity Mod Manager's installer unpacks a release ZIP, for clean installs and updates.

UMM (UnityModManagerApp/Mods.cs, InstallMod) takes the first Info.json in the archive as the mod. If that mod is
already installed it replaces the first folder of EVERY entry with that mod's folder, so an archive with several
top-level folders is flattened into one. 3.2.0 to 3.3.1 shipped three folders and lost the Venti tender that way.

Usage: python Validate.PackageLayout.py <new.zip> [older.zip ...]
"""
import hashlib, json, sys, zipfile

MAIN = 'RearrangedS282'
EXPECT = {'RearrangedS282.dll', 'RearrangedS282.Multiplayer.dll', 'Info.json',
          'assets/Tenders/Short/ccl_bundle', 'assets/Tenders/Venti/ccl_bundle',
          'assets/TankEngine/ccl_bundle'}
digest = lambda b: hashlib.sha256(b).hexdigest()
ident = lambda b: json.loads(b.decode('utf-8-sig'))['Id']

def installed(mods):
    """Folder of each mod id, first folder wins, as UMM refuses a repeated id."""
    found = {}
    for path in sorted(mods):
        folder, _, rest = path.partition('/')
        if rest.lower() == 'info.json': found.setdefault(ident(mods[path]), folder)
    return found

def umm(mods, zip_path):
    mods = dict(mods)
    with zipfile.ZipFile(zip_path) as z:
        names = [n for n in z.namelist() if not n.endswith('/')]
        first = next(n for n in names if n.split('/')[-1].lower() == 'info.json')
        target = installed(mods).get(ident(z.read(first)))
        for n in sorted(names, key=str.lower):
            mods[(target + n[n.index('/'):]) if target else n] = z.read(n)
    return mods

def plain(zip_path):
    with zipfile.ZipFile(zip_path) as z:
        return {n: z.read(n) for n in z.namelist() if not n.endswith('/')}

def main(new, older):
    want = plain(new); failures = 0
    def check(label, mods):
        nonlocal failures
        wrong = [n for n, b in want.items() if digest(mods.get(n, b'')) != digest(b)]
        owner = installed(mods).get(MAIN)
        ok = not wrong and owner == MAIN
        failures += not ok
        print(('PASS ' if ok else 'FAIL ') + label + ('' if ok else f': wrong={wrong[:4]} main in {owner}'))
    tops = {n.split('/')[0] for n in want}
    infos = [n for n in want if n.split('/')[-1].lower() == 'info.json']
    ok = tops == {MAIN} and infos == [MAIN + '/Info.json'] and all(f'{MAIN}/{e}' in want for e in EXPECT)
    failures += not ok
    print(('PASS ' if ok else 'FAIL ') + f'one top-level folder and one Info.json: {sorted(tops)} {infos}')
    short, venti = (digest(want[f'{MAIN}/assets/Tenders/{t}/ccl_bundle']) for t in ('Short', 'Venti'))
    failures += short == venti
    print(('PASS ' if short != venti else 'FAIL ') + 'Short and Venti bundles differ')
    check('clean install', umm({}, new))
    check('update over itself', umm(umm({}, new), new))
    for old in older:
        name = old.replace('\\', '/').split('/')[-1]
        check(f'update over a clean {name}', umm(plain(old), new))
        check(f'update over a mixed-up {name}', umm(umm(plain(old), old), new))
    return failures

if __name__ == '__main__':
    sys.exit(1 if main(sys.argv[1], sys.argv[2:]) else 0)
