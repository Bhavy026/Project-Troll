# 6. Release and Steam Plan

## Distribution model

- One paid Steam product.
- Windows and Linux depots under the same Steam application.
- One-time purchase.
- Offline-first single-player game.
- Optional Steam achievements and Steam Cloud.
- No custom payment or download infrastructure required for Steam distribution.

## Steam onboarding

Prepare to provide the information requested by Steamworks:
- Legal identity and contact information.
- Banking/payment details.
- Tax information.
- Signed digital agreements.
- Steam Direct fee.

Requirements and verification processes can change. Follow the current Steamworks onboarding dashboard and official documentation.

## Store page materials

- Product name and branding.
- Short description.
- Full description.
- Required capsule and library artwork.
- Accurate gameplay screenshots.
- Trailer.
- Tags and supported languages.
- Windows and Linux system requirements.
- Pricing and release date.
- Privacy disclosures if any player data is collected.

Use real in-game screenshots. Do not represent concept art as gameplay.

## Build and depot workflow

1. Create a release candidate from a known source-control commit.
2. Build Windows x86_64.
3. Build Linux x86_64.
4. Test each build outside the Unity Editor.
5. Test installation through Steam client using appropriate test branches.
6. Configure platform depots and launch options.
7. Upload through SteamPipe.
8. Submit store presence and build for review as required.
9. Address review feedback.
10. Release only after all requirements are satisfied.

## Release operations

- Tag the release commit.
- Preserve the exact release build.
- Keep a known-good previous build for rollback.
- Verify store page links and launch options.
- Monitor reviews and support channels.
- Prepare a hotfix process.

## Official resources to verify

- Steamworks: https://partner.steamgames.com/
- Steamworks documentation: https://partner.steamgames.com/doc/home
- SteamPipe: https://partner.steamgames.com/doc/sdk/uploading
- Unity downloads: https://unity.com/download
- Unity manual: https://docs.unity3d.com/Manual/
- Unity Linux build documentation: https://docs.unity3d.com/Manual/Linux.html

Check current fees, review timing, platform requirements, tax forms, Unity licensing and distribution terms before committing to launch.
