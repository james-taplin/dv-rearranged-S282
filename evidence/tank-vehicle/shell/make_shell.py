"""Build a private, read-only shell of the installed game for offline checks.

Large asset files are hard-linked and only ever read; everything that is changed is a private copy.
The start-up scene is emptied, start-up hooks are removed, VR is off and the product name differs, so no
game code runs by itself and no game setting, save or Steam session is touched. Nothing here is distributed.
usage: make_shell.py <game folder> <new shell folder> <bootstrap dll>
"""
import os, shutil, sys
from pathlib import Path
import UnityPy

game, shell, boot = (Path(p) for p in sys.argv[1:4])
if shell.exists(): raise SystemExit('Use a new folder: %s' % shell)
src, dst = game / 'DerailValley_Data', shell / 'DVShell_Data'
dst.mkdir(parents=True)
shutil.copy2(game / 'DerailValley.exe', shell / 'DVShell.exe')
shutil.copy2(game / 'UnityPlayer.dll', shell)
shutil.copy2(game / 'winhttp.dll', shell)
shutil.copytree(game / 'MonoBleedingEdge', shell / 'MonoBleedingEdge')
shutil.copytree(src / 'Managed', dst / 'Managed')
shutil.copytree(src / 'Resources', dst / 'Resources')
if (src / 'Library').exists(): shutil.copytree(src / 'Library', dst / 'Library')

def file(name):
    env = UnityPy.load(str(src / name))
    return next(iter(env.files.values()))

ggm = file('globalgamemanagers')
for o in list(ggm.objects.values()):
    if o.type.name == 'PlayerSettings':
        t = o.read_typetree(); t['companyName'], t['productName'] = 'S282Probe', 'DVShell'; o.save_typetree(t)
    elif o.type.name == 'RuntimeInitializeOnLoadManager':
        t = o.read_typetree(); o.save_typetree({k: [] for k in t})
(dst / 'globalgamemanagers').write_bytes(ggm.save())
scene = file('level0')
keep = {k: o for k, o in scene.objects.items() if o.type.name in ('RenderSettings', 'LightmapSettings', 'NavMeshSettings')}
scene.objects = keep
(dst / 'level0').write_bytes(scene.save())
need = {'globalgamemanagers.assets', 'resources.assets', 'resources.resource', 'sharedassets0.assets'}
need |= {Path(e.path).name for e in ggm.externals if e.path.startswith('sharedassets')}
linked = 0
for name in sorted(need):
    for f in (name, name + '.resS', name.replace('.assets', '.resource')):
        if (src / f).exists() and not (dst / f).exists(): os.link(src / f, dst / f); linked += 1
(dst / 'app.info').write_text('S282Probe\nDVShell')
(dst / 'boot.config').write_text('gfx-enable-gfx-jobs=0\ngfx-enable-native-gfx-jobs=0\nwait-for-native-debugger=0\nvr-enabled=0\nhdr-display-enabled=0\ngc-max-time-slice=3\n')
shutil.copy2(boot, shell / boot.name)
(shell / 'doorstop_config.ini').write_text('[General]\nenabled = true\ntarget_assembly = %s\n' % boot.name)
print('shell ready,', linked, 'read-only links')
