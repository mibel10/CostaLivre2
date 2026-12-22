# Configuração de release — Costa Livre 2

Resumo do que foi configurado em 22/12/2026. **Nenhuma build foi disparada.**

## Valores do projeto

Em `ProjectSettings/ProjectSettings.asset`:

- `companyName`: `Costa Livre`
- `productName`: `Costa Livre 2`
- `bundleVersion`: `1.0.0`
- `AndroidBundleVersionCode`: `10000`
- `applicationIdentifier`: `com.costalivre2.game` (Android, Standalone e iPhone), preservado
- Android: ARM64 (`AndroidTargetArchitectures: 2`) e IL2CPP (`scriptingBackend: 1`)
- O APK continua sendo gerado (`buildAppBundle: false`), sem AAB

**Atenção ao save local:** no Windows/Linux, `Application.persistentDataPath` inclui `companyName`. Builds antigas em `DefaultCompany` gravavam em outro diretório; para retomar saves dessas builds, copiar a pasta de dados antiga para a nova ou reimportar o save. No Android o caminho depende do pacote, que não mudou.

## Versão no CI e local

- `.github/workflows/build.yml` aceita os campos opcionais `versao` e `codigo_android`. Vazios, usa os valores de `ProjectSettings`.
- O workflow usa `versioning: Custom` do GameCI (`version` e `androidVersionCode`).
- Localmente, `CostaPlatformBuild` e `CostaUwpBuild` leem:
  - `COSTA_BUILD_VERSION` (ex.: `1.0.0`);
  - `CostaPlatformBuild` no Android também lê `COSTA_ANDROID_VERSION_CODE` (inteiro positivo).
- No CI, o GameCI entrega `VERSION` e `ANDROID_VERSION_CODE` ao editor; os build methods leem essas variáveis quando as `COSTA_*` não estão definidas. Como o projeto usa `buildMethod` próprio, o script interno do GameCI não roda e os build methods aplicam e restauram esses valores.

## Assinatura Android

O `CostaPlatformBuild` lê as variáveis locais:

- `COSTA_ANDROID_KEYSTORE_PATH`
- `COSTA_ANDROID_KEYSTORE_PASS`
- `COSTA_ANDROID_KEYALIAS_NAME`
- `COSTA_ANDROID_KEYALIAS_PASS`

Também são aceitas as variáveis equivalentes do GameCI (`ANDROID_KEYSTORE_NAME`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`). Caminhos relativos são resolvidos a partir da raiz do projeto.

Se a keystore não for informada, a build Android é assinada com a chave de debug e emite aviso — não serve para publicação.

No CI, criar uma keystore de release e guardar o arquivo e as senhas com backup fora do repositório:

```sh
keytool -genkeypair -v -keystore release.keystore -alias costalivre \
  -keyalg RSA -keysize 2048 -validity 10000 -storetype PKCS12
base64 -w0 release.keystore > release.keystore.b64
```

Cadastrar em **Settings → Secrets and variables → Actions**:

- `ANDROID_KEYSTORE_BASE64`: conteúdo Base64 de `release.keystore`
- `ANDROID_KEYSTORE_PASSWORD`
- `ANDROID_KEY_ALIAS`
- `ANDROID_KEY_ALIAS_PASSWORD`

Com todos os secrets presentes, o APK é assinado pela keystore de release (`release.keystore` gravada na raiz do workspace pelo GameCI e ignorada pelo Git). Se apenas alguns existirem, o workflow falha antes de compilar. Se nenhum existir, avisa e gera APK de debug.

## Próximo passo (manual)

1. Gerar a keystore e cadastrar os quatro secrets.
2. Disparar as quatro builds do mesmo SHA (Windows, Linux, Android e Xbox) quando autorizado.
3. Conferir no APK gerado a assinatura e a versão com `apksigner verify --verbose` e `aapt dump badging`.
