# Closed real-email Android test (0.59.6-test1)

This branch is only a separate test candidate, not an update to the installed signed game. Package `com.sealofdepths.closedtester`, code 59602, Android development/debug signer, isolated data and account storage. The existing production package, signer, update feed and saves are untouched. Production approval, receipts, and all 58 manual-review flags remain false/unapproved.

The synthetic closed-QA server is NOT compatible with this profile. Use the reviewed real-email closed-stage backend with independent fresh account/SQLite storage, owner-local HMAC tester-email allowlist, actual configured mail sender, and R3 presence capacity eight. It uses ordinary POST `/auth/v1/email/start`, `/auth/v1/email/verify`, `/auth/v1/logout` and WSS `/rpg` with protocol 6 `login_session` and R3 world negotiation. No synthetic instance, QA hello, synthetic OTP or provider override is sent. The exact owner-approved public TLS origin is an explicit build input; the client never uses production or a fallback domain. No tester email list or mail credentials goes in the app. Actual allowlist rejections and real delivery are server-side.

Before building: the owner must verify the isolated stage service is running on its approved dedicated HTTPS/WSS origin (ordinary trusted TLS, exact certificate hostname, no HTTP/WSS redirect), allowlist only intended tester addresses, verify actual OTP delivery and protocol 6 R3 negotiation with authorized test accounts, prove production account store unchanged. A source build or local mail sink does not prove real mail delivery. `SEAL_TESTER_STAGE_CONFIRMED=1` is the operator's explicit build acknowledgement after that verification, not a server attestation or automated proof. No secrets in build input except the operator's normal Unity license configuration; real mail credentials stay on server only.

Use exact reviewed combined Git tree, official V2 visual proof in `unity/Builds/ClosedQA-input/visual` and original official green R6 flight ZIP in `unity/Builds/ClosedQA-input/flight/official-r6-artifact.zip`. The latter must match artifact 18435287344 SHA256 4b44d192845387562c72bea1fbebeadb1b7df45a84b2da5f537d4cdc229b7c5d and 323710 bytes. Verify all three entries' actual SHA256. These inputs are required; do not generate or edit proof JSON. Mandatory structural, visual and both strict flight comparison gates unchanged, active gameplay still untested.

Environment:
- SEAL_CLOSED_TESTER_BUILD=1
- SEAL_TESTER_STAGE_CONFIRMED=1 (only after real isolated stage setup and authorized verification)
- SEAL_TESTER_ORIGIN (canonical owner-approved dedicated https origin, no path or port override)
- SEAL_TESTER_BUILD_TREE (reviewed exact combined Git tree)
- SEAL_QA_FLIGHT_TREE=0f11401588f31e24db10503bd16fd83fbe360d4a
- SEAL_QA_FLIGHT_REPORT_SHA256, SEAL_QA_FLIGHT_COMPARISON_SHA256, SEAL_QA_FLIGHT_PHASE_SHA256 (actual official ZIP entry digests)

Run authorized licensed Unity 6.3 Android builder:
```
Unity -batchmode -quit -projectPath "$PWD/unity" -buildTarget Android -executeMethod SealUnity.Editor.DemoCiBuilder.BuildClosedTester -customBuildPath "$PWD/unity/Builds/ClosedTester/SealOfDepths-Unity-0.59.6-closed-tester.apk"
python unity/Tools/verify_closed_qa_build.py --root unity/Builds/ClosedTester --expected-tree "$SEAL_TESTER_BUILD_TREE" --aapt <SDK-aapt> --apksigner <SDK-apksigner>
```

This does not publish to the update feed or sign with production credentials. Do not distribute until actual isolated environment is available and the test APK identity/endpoint is verified. Install alongside existing game, use only approved real-email stage accounts, actual OTP, verify 8 participants and ninth capacity rejection, chat and ordinary/sky transition, flight/landing/fall/respawn, 76-site city paths, exact same and fresh-process save/restore, reject unauthorized email, wrong OTP, expired/revoked sessions and endpoint redirect/mismatch using approved fixture only. Report real phone results; no auto-approval of 58 review sites or production. The compile-only CI uses no permit, host, mail or endpoint.
