> Историческая спецификация отдельного provider adapter (до интеграции). Для текущего совместного identity backend, точных HTTP API и game namespace см. PROVIDER-INTEGRATION-ru.md.

# Печать глубин 0.59.6: отдельный кандидат Google / Яндекс

**Статус:** приватный backend-модуль, исходники и 19/19 синтетических тестов. Реальных входов, регистрации OAuth-приложений, обращений к провайдерам, серверов и APK не было. Существующий email-auth кандидат и игровые JSON/SQLite не менялись. Здесь нет публичного HTTP listener, Unity/Android SDK и UI, и провайдеры выключены по умолчанию. Реальный вход требует отдельного согласованного этапа интеграции.

## 1. Google Credential Manager (первый приоритет)

Документация Android требует Web OAuth client ID и позволяет передать nonce в запросе Credential Manager. Сервер генерирует отдельный случайный nonce на каждый запрос, opaque challenge ID и app-only binding. Приложение использует полученный nonce без преобразований в setNonce(), Web ID в setServerClientId(); передает серверу ID token, challenge и binding по HTTPS. Сервер потребляет challenge ровно один раз, проверяет подпись библиотеками PyJWT/cryptography (RS256, RSA ≥2048), фиксированный Google JWK endpoint, issuer, **точный Web client ID в aud**, допустимый Android / Web client ID в azp, если предъявлен, iat/exp и точный nonce. Публичный tokeninfo endpoint не используется. Кэш JWKS ограничен 16 ключами, учитывает Cache-Control, максимум 3600s, повторная загрузка не чаще 30s; просроченные/неизвестные/дублированные ключи приводят к отказу. HTTP TLS с системной проверкой CA, без редиректов и URL из токена.

Устойчивая идентичность — Google sub + настроенный client namespace, а не email (даже email_verified). Никакие адреса, имена или provider ID из клиентского JSON не принимаются без криптографического доказательства. Повторный вход с тем же sub получает тот же локальный случайный ID. Прямая подпись не написана вручную: действительные RSA подписи и подмена ключа проверены с использованием PyJWT 2.13.0 / cryptography 50.0.0.

Владельцу требуется настройки **одного Google Cloud проекта**:

1. Google Auth Platform → Branding/Audience: название «Печать глубин», логотип, контакты, политика конфиденциальности и необходимые условия; External audience и тестовые аккаунты в тестовом режиме, затем требуемая проверка/публикация. Не выбирать Personal-only режим для тестировщиков. Допуск детских аккаунтов зависит от правил Google и настроек конкретного аккаунта; email остаётся резервным способом.
2. Clients → Android OAuth client: точный существующий applicationId из текущего подписанного Unity APK (НЕ новый package) и SHA-1 отпечаток **реального сертификата установленного APK**, не debug или upload key. Если будет Play App Signing, для Play используйте сертификат подписи, выдаваемый Play, а не загрузочный ключ.
3. Clients → Web application OAuth client: получить Web client ID вида …apps.googleusercontent.com. Android SDK и backend должны ожидать этот же Web ID. Сохранить Android client ID отдельно; список разрешённых presenter IDs фиксируется сервером. Web client secret не требуется для проверки ID token, не встраивать секрет в APK.
4. Не менять существующую APK подпись ради OAuth. Нужны только не-секретные certificate fingerprints (SHA-1 и SHA-256), app package и client IDs. Их можно сверить командой apksigner verify --print-certs для текущего официального подписанного APK. Сам signing key, пароли и OAuth client secrets не присылать в чат.

## 2. Яндекс: прямой LoginSDK остаётся выключенным

Официальные Android LoginSDK 3.1.3 options/методы документируют получение OAuth bearer и JWT, но не предоставляют серверный nonce в запросе/утверждении. Документированный JWT HS256 содержит временные поля и UID/PSUID; aud и nonce не документированы. JSON user-information подтверждает client_id, но не доказывает свежую привязку к конкретному входу нашего backend. Поэтому напрямую принимать LoginSDK OAuth token/JWT или проверять только client_id и создавать аккаунт нельзя. Код явно отказывает в таком способе. Никаких декоративных кнопок «войти через Яндекс» до готовой интеграции.

**Безопасный альтернативный кандидат:** официальный browser authorization code + state + PKCE S256 (не LoginSDK). Backend генерирует state, app-only binding и PKCE verifier; в авторизационную страницу передаёт только state и S256 challenge. Будущий Android Custom Tab открывает официальный OAuth URL. Яндекс перенаправляет браузер на единственный настроенный HTTPS callback. Backend проверяет одноразовый state, принимает короткоживущий code, сохраняет его только во временной закрытой записи; callback не выдаёт игровой токен, не сообщает verifier и не возвращает code приложению. App опрашивает завершение по своему challenge + binding. Backend атомарно потребляет транзакцию и обменивает code на access token, используя **тот же серверный PKCE verifier**. Проверяет user-info JSON с официального TLS endpoint и строго заданным client_id; локальный identity key — PSUID + client ID, никакого email matching. Код/временный verifier удаляются при потреблении или через prune; access и refresh токены не сохраняются. Код в URL callback не должен записываться в access-log, browser redirect to app не передает code или token. В продакшене отдельно проверить actual redirect/Custom Tab, callback routing, UI, bounded outbound worker/deadline и очистку не реже минуты.

Для владельца после отдельного согласования:

1. Яндекс OAuth → приложение **для авторизации пользователей**, название проекта, контакты, иконка и верификация сервиса.
2. Для browser flow выбрать веб-платформу и строго один HTTPS redirect URI, например https://<game-domain>/auth/v1/provider/yandex/callback (placeholder, данный URI пока НЕ создан и НЕ разрешён сервером).
3. Получить Client ID. Официальное code+PKCE описание позволяет обмен с S256 verifier без client secret. Если в будущем выбрана confidential конфигурация с secret, он только на сервере в private secret file, не в APK/Git.
4. Для будущего **нативного** LoginSDK дополнительно регистрируют Android package name, SHA-256 реального APK signer и Google Play URL (когда доступен). Не включать native LoginSDK вход до официально доказуемой server-side transaction proof; этот модуль его не активирует.

## 3. Изоляция, ограничения, миграция

Обе возможности выключены по умолчанию. Для будущей сборки конфигурации есть build_reviewed_production_flow(): отдельные gates на Google и Yandex browser и отдельное разрешение исходящего трафика. Native Yandex gate всегда запрещён. Конструирование объекта не делает сетевых запросов, а отзывы, callbacks и HTTP endpoints ещё не подключены. Тестовая среда принудительно запрещала любое создание реального HTTPS opener.

ProviderStore создаёт отдельную SQLite (0700 каталог, 0600 файл, отдельный 256-bit HMAC key). HMAC от provider/client/subject скрывает raw subject; email не читается для mapping и не сохраняется. Игровый session token 64hex сохраняется только как SHA-256, TTL30d, logout отзывает. Replay ledger хранит HMAC proof, challenge одноразовый 5 минут, app-only binding; 8 challenges/source/10min и 30/min global. SQLite BEGIN IMMEDIATE обеспечивает атомарность, source должен поступать из уже проверенной транспортной обвязки, не из клиентского JSON. Внутренние методы хранения нельзя публиковать как HTTP endpoints. Короткоживущие verifier/code удаляются при завершении и prune (secure_delete включен, temporary DB и journal должны оставаться закрыты). Никакого автоматического объединения, даже если email совпадает у Google, Яндекса и email-only аккаунта; в этом модуле вообще нет публичного linking.

Provider DB возвращает тип provider. Текущий ранее подготовленный Godot email backend принимает только legacy/email; поэтому даже этот новый session не станет игровым входом до отдельной явной интеграции provider namespace с тем же single writer и защитой от коллизий. Перед внедрением отдельно решить миграцию общего account ledger, capacity 256, UID collision с legacy/email, совместные бэкапы/rollback и контролируемое связывание существующего аккаунта через двойное доказательство: уже авторизованный игровой сеанс плюс новая provider proof. Не смешивать секреты и не менять действующие четыре слота.

## 4. Проверки

- 19 тестов Python, PyJWT 2.13.0 и cryptography 50.0.0. Fixture RSA key generated locally; все провайдерские идентичности синтетические.
- Подпись/issuer/audience/presenter/nonce/freshness, другое RSA key, отклонение HS256 и внешнего key URL, exact Web ID, replay и параллельный redeem, logout/expiry.
- Яндекс state, S256 PKCE, app binding, replay/expired callbacks, неправильный client_id, попытка обменять code другой транзакции.
- Stable subject mapping, разные провайдеры и subject не объединяются по email, невозможность передать произвольный account_ID, private DB, отсутствие raw session/access/refresh token и внешнего raw subject.
- Никаких живых запросов: HTTPS opener patched to raise AssertionError. Документированные network transport codepaths не выполнялись; это не подтверждает реальную авторизацию. Native Android SDK, реальные provider JWKS, реальные callback/token exchange, production Caddy и Unity не проверялись.

## Официальные источники (проверены 1 января 2027)

- [Android Credential Manager: Sign in with Google](https://developer.android.com/identity/sign-in/credential-manager-siwg-implementation)
- [Google: ID token validation on backend](https://developers.google.com/identity/sign-in/android/backend-auth)
- [Google OIDC claims (sub, nonce, azp)](https://developers.google.com/identity/openid-connect/reference)
- [Google OAuth Android and Web client setup, SHA-1](https://codelabs.developers.google.com/sign-in-with-google-android)
- [Google Auth Platform setup](https://support.google.com/cloud/answer/15544987)
- [Google signing certificate fingerprints](https://developers.google.com/android/guides/client-auth)
- [Яндекс LoginSDK overview](https://yandex.ru/dev/id/doc/ru/mobileauthsdk/about)
- [Яндекс Android SDK methods / auth options](https://yandex.ru/dev/id/doc/ru/mobileauthsdk/android/3.1.3/sdk-android-methods)
- [Яндекс JWT claims](https://yandex.ru/dev/id/doc/ru/tokens/jwt)
- [Яндекс user-info, client_id / psuid](https://yandex.ru/dev/id/doc/ru/user-information)
- [Яндекс code callback с state и PKCE S256](https://yandex.ru/dev/id/doc/ru/codes/code-url)
- [Яндекс регистрация приложения для авторизации](https://yandex.ru/dev/id/doc/ru/register-auth)
- [Яндекс Android package / SHA-256 / Play URL](https://yandex.ru/dev/id/doc/ru/mobileauthsdk/android/3.1.3/sdk-android)
