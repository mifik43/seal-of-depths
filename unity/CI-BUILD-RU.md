# Сборка Unity Demo для Android и браузера

Это отдельный вертикальный срез Unity, а не порт всей текущей игры Godot. Он не использует боевую базу, игровой кабинет, сетевые ключи или подпись Android-версии Godot. Ничего не публикуется автоматически в магазины, на сайт или в Releases.

## 1. Первый запуск сборок через GitHub

На данный момент в облачном рабочем окружении нет установленного лицензированного Unity Editor. Для компиляции требуется действующая лицензия Unity. Unity Personal подходит только при соблюдении условий её бесплатного использования. Проверьте условия на [странице Unity Personal](https://unity.com/products/unity-personal).

Если у вас Personal:

1. Установите [Unity Hub](https://unity.com/download), войдите **в собственную** учётную запись Unity. Откройте **Preferences → Licenses → Add → Get a free personal license**.
2. Найдите созданный лицензированный файл `Unity_lic.ulf`, в Linux обычно `~/.local/share/unity3d/Unity/Unity_lic.ulf`, в Windows `C:\ProgramData\Unity\Unity_lic.ulf`. Не используйте ручную генерацию или обход активации. Если файл не появляется, следуйте официальной процедуре Hub или обратитесь в поддержку Unity.
3. Откройте [Actions secrets своего репозитория](https://github.com/mifik43/seal-of-depths/settings/secrets/actions). В **New repository secret** создайте три секрета:
   - `UNITY_LICENSE` — полное содержимое собственного .ulf-файла.
   - `UNITY_EMAIL` — ваш логин Unity.
   - `UNITY_PASSWORD` — пароль Unity.
   Значения вводить **только** в защищённую форму GitHub, не отправлять в чат, issue, коммит, логи или скриншоты. Не отключать MFA ради CI. Если сохранение облачных учётных данных нежелательно, выберите локальную сборку ниже.
4. После получения лицензии для CI выйдите из Unity Hub, если это нужно для освобождения места текущей Personal-лицензии. Не деактивируйте чужие лицензии и не меняйте тариф.
5. [Actions](https://github.com/mifik43/seal-of-depths/actions) → **Unity demo — Android and WebGL**, откройте последний запуск из ветки `engine/unity`. После настройки секретов нажмите **Re-run all jobs**. Workflow автоматически появляется при push; на ветке, отличной от default, кнопка ручного запуска workflow может отсутствовать, поэтому в таком случае используйте повторный запуск существующего workflow.

GameCI принимает лицензию через GitHub Actions secrets. Текущий workflow рассчитан на Unity Personal. Для уже приобретённой профессиональной лицензии нужна отдельная согласованная настройка `UNITY_SERIAL`, либо существующий лицензирующий сервер. Не приобретайте лицензию для выполнения этой инструкции автоматически.

[GameCI: активация](https://game.ci/docs/github/activation/) · [GameCI: сборка](https://game.ci/docs/github/builder/) · [GameCI: возврат лицензии](https://game.ci/docs/github/returning-a-license/)

Два запуска компилятора выполняются последовательно, чтобы не конфликтовать с одной лицензией. Образы Unity 6.3 LTS 6000.3.31f1 с Android и WebGL support закреплены точными digest. Workflow сохраняет артефакты только при успешной проверке сборки. Пакеты Ubuntu/Blender и Unity импортируют разрешённые ранее материалы и модели из `godot/assets`; исходное дерево Godot не меняется.

## 2. Где найти результат

В успешно завершённом Actions run внизу страницы **Artifacts**:

- **SealOfDepths-Unity-Android-N**: распаковать архив, установить `SealOfDepths-Unity-demo.apk` на ARM64 Android 8.0+ (API 26). Это тестовый APK, подписанный штатной debug-подписью Unity. Отдельный ID `com.sealofdepths.unitydemo` защищает существующую Godot-игру от замены. Перед первой установкой Android может запросить разрешение на установку из источника, которым открыт APK. Ключ для debug может отличаться в следующих CI-запусках, поэтому обновление поверх старого тестового APK не гарантируется. Если Android требует удалить предыдущую демоверсию, удаляйте только Unity Demo и лишь после сохранения нужных данных.
- **SealOfDepths-Unity-WebGL-N**: распаковать весь архив; нельзя вынимать только HTML. Для локальной проверки (из корня распакованного архива):
  ```bash
  python3 -m http.server 8765 --bind 127.0.0.1
  ```
  Открыть в браузере <http://127.0.0.1:8765/>. Если архив распаковал файлы в отдельную папку, сначала перейти в папку, содержащую `index.html`. На публичном сервере разместить весь каталог отдельно от основной игры через HTTPS, с MIME `application/wasm` для .wasm. Эта тестовая сборка не применяет gzip/Brotli на этапе экспорта, чтобы отказаться от специальных compression headers. Для окончательной публикации их можно включить и правильно настроить сервер. Сам факт успешной компиляции не подтверждает работу на всех телефонах и браузерах.

## 3. Сборка без передачи лицензии GitHub (собственный ПК)

Установите лицензированный Unity **6000.3.31f1** через Hub вместе с модулями **Android Build Support** (SDK & NDK Tools, OpenJDK) и **Web Build Support**. Загрузите полный ZIP проекта либо клонируйте ветку `engine/unity`.

Для облегчённого Git-варианта из корня репозитория:

```bash
python3 -m pip install Pillow
python3 unity/Tools/prepare_textures.py godot/assets
blender -b --python-exit-code 1 --python unity/Tools/convert_models.py -- godot/assets
python3 unity/Tools/validate_project.py
```

В Hub добавьте папку `unity` как проект, откройте редактор, выберите **Seal of Depths → Create or open Unity demo**. Нажмите Play для проверки перед сборкой.

Чтобы получить ровно те же CI-артефакты, закройте проект и выполните из корня репозитория, подставив фактический путь к уже активированному Editor:

```bash
UNITY_EDITOR="$HOME/Unity/Hub/Editor/6000.3.31f1/Editor/Unity"
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD/unity" \
  -buildTarget Android -executeMethod SealUnity.Editor.DemoCiBuilder.Build \
  -logFile "$PWD/unity-android-build.log"
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD/unity" \
  -buildTarget WebGL -executeMethod SealUnity.Editor.DemoCiBuilder.Build \
  -logFile "$PWD/unity-web-build.log"
```

Ожидаемые результаты: `unity/Builds/SealOfDepths-Unity-demo.apk` и `unity/Builds/Web/index.html`. Проверка файлов:
```bash
python3 unity/Tools/verify_player_build.py Android
python3 unity/Tools/verify_player_build.py WebGL
```
Не публикуйте весь Editor.log: там может быть информация об окружении или лицензии. При ошибке передавайте только безопасный отрывок сообщения компилятора.

## 4. Что проверено сейчас

До появления действующей Unity-лицензии нельзя утверждать, что APK или WebGL собраны. Файлы CI и сборочный С# метод подготовлены, исходные материалы проверены отдельно, но лицензированная компиляция самого проекта, GPU, физический Android и браузер остаются обязательными следующими проверками.
