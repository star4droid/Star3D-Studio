"""Makes src/Editor.Android/Assets/player.kit: what a finished game needs and the editor's own package doesn't already carry.
Libraries that both apps get from the same .NET pack are only listed in shared.txt with their check number; the editor copies them out of its own APK.
usage: make-kit.py            makes the kit from the built player
       make-kit.py check APK  makes sure that every shared library in the editor's APK is the same one"""
import os, sys, zipfile
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
pub = os.path.join(root, 'src/Player.Android/bin/Release/net11.0-android/publish')
kit = os.path.join(root, 'src/Editor.Android/Assets/player.kit')
own = ('libassembly-store.so', 'libxamarin-app.so')  # different in every app
if len(sys.argv) > 2 and sys.argv[1] == 'check':
    k = zipfile.ZipFile(kit); have = {i.filename: i.CRC for i in zipfile.ZipFile(sys.argv[2]).infolist()}; bad = []
    for l in k.read('shared.txt').decode().split('\n'):
        name, crc = l.split()
        if name not in k.namelist() and have.get(name) != int(crc, 16): bad.append(name)
    print('shared libraries match' if not bad else 'DIFFERENT: ' + ', '.join(bad)); sys.exit(1 if bad else 0)
apk = zipfile.ZipFile(os.path.join(pub, 'com.star3d.player-Signed.apk')); aab = zipfile.ZipFile(os.path.join(pub, 'com.star3d.player.aab'))
os.makedirs(os.path.dirname(kit), exist_ok=True); libs = []
with zipfile.ZipFile(kit, 'w') as o:
    def put(name, data, method=zipfile.ZIP_DEFLATED):
        i = zipfile.ZipInfo(name, (1981, 1, 1, 0, 0, 0)); i.compress_type = method; o.writestr(i, data, method, 9)
    for i in apk.infolist():
        if i.filename.startswith('lib/'):
            libs.append(f'{i.filename} {i.CRC:08x}')
            if i.filename.endswith(own): put(i.filename, apk.read(i))
        elif i.filename in ('classes.dex', 'res/mipmap-anydpi-v26/icon.xml', 'res/xml/splits0.xml'): put(i.filename, apk.read(i))
        elif i.filename == 'resources.arsc': put(i.filename, apk.read(i), zipfile.ZIP_STORED)
    put('aab/resources.pb', aab.read('base/resources.pb')); put('aab/native.pb', aab.read('base/native.pb')); put('aab/icon.xml', aab.read('base/res/mipmap-anydpi-v26/icon.xml')); put('shared.txt', '\n'.join(libs))
print('player.kit', os.path.getsize(kit))
