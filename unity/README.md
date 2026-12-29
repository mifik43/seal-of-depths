## Мобильное направление 0.3 — Имперское фэнтези

Основная целевая платформа теперь Android ARM64, Unity 6.3 / URP.
Автоматическая сборка WebGL отключена; исходники и прежние релизы сохранены.
Художественная цель — оригинальная стилизованная 3D RPG с плавной анимацией
в духе восточных RPG и русским имперским декором конца XVIII–XIX веков,
без претензии на историческую реконструкцию. Пастельные купеческие дома,
лепные наличники, медные купола, фонари, мундиры, сабли и мягкая цветовая палитра.
Авторский URP-шейдер Imperial Cel для кожи, ткани и фасадов использует мягкие цветовые ступени, подсветку края и реальные тени. Персонажи имеют отдельные суставные pivots, плавное смешивание ходьбы и
замаха, а одежда — объёмный профиль со складками. Это первый проход стиля,
не финальная художественная модель/скелетная анимация профессионального качества.
На Android остаются три профиля качества; по умолчанию сбалансированный.

# Печать глубин — Unity / экспериментальная 3D-версия

Это **отдельный вертикальный срез** на Unity, не перенос всей игры и не
замена опубликованной Godot-версии. Нет подключения к аккаунтам,
производственному API, оплатам, старым сохранениям или чужим данным.
В этой версии можно сравнить свет, материалы и управление.

## Что открыть

- Unity Hub → установить **Unity 6.3 LTS 6000.3.31f1**. Эта версия от
  17.12.2026 включает исправления JDK для Android. Если Hub предлагает более
  новый исправленный патч **6000.3.x**, он также предпочтителен для разработки.
- В Unity Hub выбрать **Add → Add project from disk**, указать каталог,
  содержащий `Assets`, `Packages`, `ProjectSettings`.
- Дождаться импорта URP и текстур. Если Unity предлагает открыть в Safe Mode
  из-за ошибок компиляции, не игнорировать ошибки, а сохранить их лог.
- В верхнем меню Unity выбрать **Seal of Depths → Create or open Unity demo**.
  Команда создаёт настоящие URP assets, материалы, профиль цветокоррекции,
  сцену `Assets/Scenes/SealOfDepths.unity` и добавляет её в Build Settings.
  Повторный запуск открывает сцену, не перезаписывая уже сохранённые её правки.
- Нажать **Play**. Сам мир строится нативными Unity GameObject и Mesh в
  Awake компонента DemoBootstrap; в Edit Mode без Play сцена содержит
  загрузчик. Это намеренный способ сделать проект воспроизводимым без
  вручную написанного большого Unity YAML.

### Управление

ПК: клик в окне Game захватывает мышь, WASD — ходьба, Shift — бег,
E — взаимодействие, ЛКМ — удар, Q — магия, R/ПКМ — блок, Space — уворот,
H — зелье, Tab — персонаж, Esc — освобождение курсора, F2 — качество.
На сенсорном экране: левый джойстик — ходьба/бег, свободная правая зона —
обзор, шесть крупных кнопок внизу справа. HUD учитывает безопасную область
экрана и ориентацию; панели героя и задания не заменяют окно боя.

В 0.2: возьми поручение Арины, войди в руины, победи двух часовых и стража
Лунного камня. Сундук защищён стражем. Добыча выдаётся единожды.
Противники патрулируют, преследуют при видимости, предупреждают замахом
и атакуют вблизи; можно блокировать, отступать, уклоняться, лечиться
и применять магию. Опыт, уровни, сила, монеты и зелья видны в HUD и
рюкзаке. Личный кабинет, сетевой режим и старые сохранения ещё не перенесены.

## Технологии и графика

Unity **6.3 LTS**, **URP 17.3.0**, Forward rendering, Linear color space,
мягкие тени, ACES, умеренный bloom и цветокоррекция. Не HDRP:
URP поддерживает WebGL2, Android/OpenGL ES 3/Vulkan, настольные API.
Три режима изменяют render scale/MSAA/дальность теней; низкий отключает
постобработку. Это параметры, а не утверждение о конкретном FPS устройства.

Две настоящие 3D-зоны, рельеф с MeshCollider, коллизии домов, моста, стен,
светильники, PBR-фактуры с нормалями, AO и metallic/smoothness, 6
фотограмметрических моделей FBX, анатомическая голова CC0; 63 текстуры PNG, оригинальные геометрические
деревья с alpha cutout листвой, архитектура и реликварий. Все материалы
перенесены с сохранением CC0/авторства (см. NOTICE.md).

## Сборка

В Unity Hub установите соответствующий модуль именно для вашей версии Editor:
Web Build Support; Android (SDK, NDK, OpenJDK); Windows/Linux Build Support
по необходимости. В Unity: File → Build Profiles → выбрать нужную
платформу → Switch Platform; затем **Seal of Depths → Build current platform**.

Выходы:
- WebGL: `Builds/Web/` (запускать через HTTP(S), не через file://; для
  локальной проверки можно Build And Run в Unity).
- Android: `Builds/SealOfDepths.apk` (тестовая APK; публикация в магазине
  требует отдельной подписи, compliance, политики конфиденциальности).
- Windows: `Builds/Windows/SealOfDepths.exe`.
- Linux: `Builds/Linux/SealOfDepths.x86_64`.

Поддержка платформ **подготовлена**, но фактические сборки на них не
проверены в этой среде. Не распространять неподтверждённую сборку как
релиз. Для CI после установки лицензированного Editor:

```bash
UNITY=/path/to/Unity
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" \
  -executeMethod SealUnity.Editor.DemoProjectBuilder.GenerateDemo \
  -logFile ./unity-import.log
"$UNITY" -batchmode -nographics -projectPath "$PWD" \
  -runTests -testPlatform EditMode -testResults ./test-results.xml \
  -logFile ./unity-tests.log
"$UNITY" -batchmode -quit -projectPath "$PWD" -buildTarget WebGL \
  -executeMethod SealUnity.Editor.DemoProjectBuilder.BuildCurrent \
  -logFile ./unity-build-web.log
```

Unity требует действующее лицензионное разрешение пользователя/организации.
Не включать активацию, пароли, ключи подписи в репозиторий. Для релиза отдельно
проверить Unity license/порог коммерческого использования.

## Проверки и ограничения

В среде разработки не установлены Unity Editor, Unity Hub, .NET SDK или
C# compiler; нет доступной подтверждённой Unity лицензии. Поэтому
**не заявляем, что C# скомпилирован, Unity сцена отрисована или APK/WebGL собраны**.
Исходники, зависимости, текстуры, FBX и структура проверены статически
(`python Tools/validate_project.py`), в проекте есть NUnit EditMode тесты:
правила квеста и геометрия рельефа/кровли/профилей. Они предназначены для
запуска реальным Unity Editor и здесь не были выполнены. Интеграционное
тестирование мыши, сенсора и GPU входит в следующий шаг после первого импорта.

## Повторное получение ассетов без лишних бинарников в Git

В полном каталоге/ZIP уже есть готовые PNG и FBX. Если нужны только
исходники и экономный Git-коммит, можно не добавлять
`Assets/Resources/Textures/*.png` и `Assets/Resources/Models/*.fbx`
(их .meta и manifest сохранить); затем из локальной **существующей**
авторизованной копии Godot RPG повторить:

```bash
python -m pip install Pillow
python Tools/prepare_textures.py /path/to/godot/assets
blender -b --python Tools/convert_models.py -- /path/to/godot/assets
python Tools/validate_project.py
```

Если Unity-проект находится в ветке общего репозитория в папке `unity/`, команды из корня репозитория:

```bash
python unity/Tools/prepare_textures.py godot/assets
blender -b --python unity/Tools/convert_models.py -- godot/assets
python unity/Tools/validate_project.py
```

Это не скачивает защищённую музыку или игровые ресурсы. Конвертация берёт
только имеющиеся материалы из локального каталога, с исходной атрибуцией.
Unity сам создаст Library и временные файлы при первом запуске; туда
не следует добавлять реальные учётные данные, лицензии или ключи.

## Официальные источники Unity

- [6.3 LTS 6000.3.31f1 release notes](https://unity.com/releases/editor/whats-new/6000.3.31f1)
- [URP requirements and graphics APIs](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/requirements)
- [URP 17.3.0 API: UniversalRenderPipelineAsset.Create](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/api/UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset.html)
- [Unity BuildPipeline](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/BuildPipeline.BuildPlayer.html)
- [Unity Test Framework 1.6](https://docs.unity3d.com/Packages/com.unity.test-framework@1.6/manual/index.html)
