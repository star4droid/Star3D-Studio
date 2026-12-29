"""Writes THIRD-PARTY-NOTICES.txt: the licences of everything inside the app. The editor shows the same file in Settings > Licences.
Run it again after a library is added or its version changes (dotnet restore first).
usage: python3 tools/notices.py"""
import glob, os, re
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); nuget = os.environ.get('NUGET_PACKAGES', os.path.expanduser('~/.nuget/packages'))
def read(p): return open(p, encoding='utf-8-sig', errors='replace').read().replace('\r', '').strip()
def own(p): return read(os.path.join(root, p))
def pack(name, *files):
    d = sorted(glob.glob(f'{nuget}/{name}/*/'), key=lambda x: [int(n) for n in re.findall(r'\d+', os.path.basename(x[:-1]))])[-1]
    return '\n\n'.join(read(d + f) for f in files)
def mit(who): return f'''The MIT License (MIT)

{who}

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.'''
stb = own('native/stb_truetype.h'); stb = stb[stb.rindex('This software is available under 2 licenses'):].rstrip('*/ \n-')
parts = [
    ('PhysX 4.1', 'BSD-3-Clause', own('native/licenses/PhysX.md')),
    ('Box2D 3.1.1', 'MIT', own('native/licenses/Box2D.txt')),
    ('HarfBuzz 10.1.0', 'Old MIT', own('native/licenses/HarfBuzz.txt')),
    ('Recast and Detour', 'zlib', own('native/recast/License.txt')),
    ('ufbx', 'MIT', own('native/ufbx/LICENSE')),
    ('miniaudio', 'MIT-0', own('native/audio/LICENSE-miniaudio.txt')),
    ('ASTC Encoder', 'Apache 2.0', own('native/astc/LICENSE.txt')),
    ('stb_truetype', 'MIT', stb),
    ('Icons, fonts and smaller parts', 'ISC, MIT, OFL, BSD, Apache', own('src/Editor/Assets/licenses.txt')),
    ('Avalonia', 'MIT', mit('Copyright (c) AvaloniaUI OÜ\nAll Rights Reserved')),
    ('AvaloniaEdit', 'MIT', mit('Copyright (c) 2017 Eli Arbel\nCopyright (c) AlphaSierraPapa for the SharpDevelop Team')),
    ('MicroCom', 'MIT', mit('Copyright (c) 2021 Nikita Tsukanov')),
    ('Skia and SkiaSharp', 'BSD-3-Clause, MIT', pack('skiasharp.nativeassets.android', 'LICENSE.txt', 'THIRD-PARTY-NOTICES.txt')),
    ('Roslyn C# compiler', 'MIT', mit('Copyright (c) .NET Foundation and Contributors. All rights reserved.')),
    ('Mono.Cecil', 'MIT', mit('Copyright (c) 2008 - 2015 Jb Evain\nCopyright (c) 2008 - 2011 Novell, Inc.')),
    ('Clipper2', 'Boost 1.0', pack('clipper2', 'License.txt')),
    ('.NET', 'MIT', pack('microsoft.netcore.app.runtime.android-arm64', 'LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT')),
    ('AndroidX', 'Apache 2.0, MIT', pack('xamarin.androidx.core', 'LICENSE.md', 'THIRD-PARTY-NOTICES.txt')),
]
with open(os.path.join(root, 'THIRD-PARTY-NOTICES.txt'), 'w', encoding='utf-8', newline='\n') as o:
    o.write('Star3D Studio contains the software below. Every part keeps its own licence.\nGames exported with it contain the parts of the engine: PhysX, Box2D, HarfBuzz, Recast and Detour, miniaudio, stb_truetype, .NET and the smaller parts.\n')
    for name, kind, text in parts: o.write(f'\n=== {name} | {kind}\n\n{text}\n')
print(len(parts), 'parts,', os.path.getsize(os.path.join(root, 'THIRD-PARTY-NOTICES.txt')), 'bytes')
