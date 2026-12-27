# Star3D Studio

محرك ومحرر ألعاب 3D و2D كامل يعمل على هاتف أندرويد نفسه، بأسلوب Unity: مشاهد وكائنات ومكونات وسكربتات C# وبرمجة مرئية، ثم تصدير اللعبة كملف APK أو AAB من الهاتف.

A 3D and 2D game engine and editor that runs on an Android phone, in the style of Unity. Scripts are C# with the same class names as Unity (`using UnityEngine;` is read as the engine's own namespace). Finished games are exported on the phone as APK or AAB. English notes are at the end.

## ما فيه

| القسم | المحتوى |
| --- | --- |
| المحرر | مشهد، شجرة، خصائص، ملفات، سجل، تراجع وإعادة، Prefabs، عربي وإنجليزي، كل اتجاهات الشاشة |
| الرسم | OpenGL ES 3، مواد PBR، ظلال متدرجة، إضاءة مخبوزة، مؤثرات ما بعد الرسم، أرض Terrain، شيدر بالنص وبالعقد |
| الفيزياء | PhysX 4.1 للثلاثي الأبعاد، وBox2D 3 للثنائي، وقماش |
| الحركة | Animator، نماذج FBX/GLB/OBJ، ربط العظام IK، خط زمني Timeline، Cinemachine |
| الواجهة | Canvas ونصوص TextMeshPro بالعربية وأزرار وقوائم وتخطيط تلقائي |
| غير ذلك | صوت ومازج، فيديو، جسيمات، مسارات NavMesh، بلاطات 2D، نظام إدخال وأيدي تحكم |
| البرمجة | C# يُترجم على الهاتف، برمجة مرئية، مصحح أخطاء بنقاط توقف، مراقب أداء |
| النشر | APK موقّع وAAB لمتجر Play، مفاتيح توقيع، مستويات جودة |

## ترتيب المجلدات

| المجلد | ما فيه |
| --- | --- |
| `src/Engine` | المحرك نفسه، بلا أي واجهة محرر. تستخدمه الألعاب المصدّرة أيضاً |
| `src/Scripting` | ترجمة السكربتات والبرمجة المرئية ومصحح الأخطاء |
| `src/Packing` | صناعة APK وAAB والتوقيع والمفاتيح |
| `src/Editor` | المحرر (Avalonia) |
| `src/Editor.Android` | تطبيق المحرر على الهاتف |
| `src/Editor.Desktop` | نفس المحرر على الكمبيوتر، للتجربة والفحص |
| `src/Player.Android` | المشغّل الذي تُصنع منه الألعاب المصدّرة |
| `native` | مكتبة C++ (PhysX وBox2D وufbx وHarfBuzz وminiaudio وRecast) وملفاتها الجاهزة |
| `tests` | اختبارات كل قسم |
| `labs` | تجارب قياس السرعة الأولى |

## البناء

المطلوب: ‎.NET SDK 11.0.101 وJava 21 وAndroid SDK (المنصة 37 وbuild-tools 37.0.0) وPython 3.

```bash
dotnet workload install android --version 11.0.101.2
bash tools/build-apk.sh -p:AndroidSdkDirectory=$ANDROID_HOME -p:JavaSdkDirectory=$JAVA_HOME
```

الناتج: `src/Editor.Android/bin/Release/net11.0-android/publish/com.star4droid.studio-Signed.apk`

لا يكفي بناء `Editor.Android` وحده، لأن السكربت يبني المشغّل أولاً ويضعه داخل المحرر (`player.kit`).

### من GitHub

Actions ← **Build APK** ← Run workflow. يعمل يدوياً فقط، والملف يظهر في أسفل صفحة التشغيل.

بلا مفتاح توقيع في أسرار المستودع يوقَّع الملف بمفتاح مؤقت، فلا يُثبَّت فوق نسخة موقعة بمفتاح آخر. لتثبيت المفتاح أضف السر `ANDROID_KEYSTORE_BASE64`، وهو ملف `debug.keystore` محوّلاً إلى base64 (الاسم `androiddebugkey` وكلمة المرور `android`).

### على الكمبيوتر

```bash
dotnet run --project src/Editor.Desktop -c Release -- --projects ~/Star3D
```

## الاختبارات

كل مجلد في `tests` برنامج مستقل يطبع `ALL n OK` أو ما فشل:

```bash
cd tests/Physics.Tests && dotnet run -c Release
```

بعض الاختبارات تقرأ نماذج وملفات من خارج المستودع، فتحتاج مساراتها في أول الملف.

## حدود معروفة

- يحتاج أندرويد 8 أو أحدث، ومعالج 64 بت (arm64)، وOpenGL ES 3.1.
- الألعاب المصدّرة لأندرويد arm64 فقط.
- شيدرات Unity المكتوبة بـ ShaderLab/HLSL لا تعمل. الشيدر هنا GLSL أو بالعقد.
- إضافات Unity الجاهزة (DLL وحزم Asset Store التي تعتمد على محرر Unity) لا تعمل.

## English

`src/Engine` is the runtime, `src/Editor` the editor, `src/Player.Android` the shell that exported games are made from, and `src/Packing` writes and signs APK and AAB files without any Android tools. Build with `tools/build-apk.sh` (it builds the player first and embeds it), or start the **Build APK** workflow by hand. The app needs Android 8+, arm64 and OpenGL ES 3.1.
