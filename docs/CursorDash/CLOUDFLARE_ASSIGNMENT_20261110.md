# D-085 Cloudflare 과제용 Web 빌드

아래 주소와 설정은 2026-11-10 최초 배포 당시의 기록이다. 이후 경량화와 운영 주소 변경은 [현재 상태와 배포 이력](STATUS.md)에서 확인할 수 있다.

2026-11-10 Cloudflare 배포 완료. 공개 주소는 https://cursordash.molphone0328.workers.dev/ 이다. 이전 실패 기록 세 건은 `main`에서 실행됐으며 `gh-pages` 설정 저장 후에도 이전 실행을 재시도한 이력이 남아 있었다. 사용자가 GitHub 본인 확인을 완료한 뒤 Cloudflare의 Git 연결 경고가 사라졌고 사용 가능한 빌드 토큰이 표시됐다. 이후 사용자 승인으로 `gh-pages`에 빈 커밋 `9ca5555b38e12c1ad52d2b4f5075c5c3cbacef1d`을 정상 푸시했다. 파일 트리는 `033d6c0`과 정확히 같다.

새 Cloudflare 빌드 `6ac27361`은 `gh-pages`와 `9ca5555`를 표시했고 설정 파일과 `web/index.html`을 찾아 정적 파일을 업로드했다. 대시보드에서 버전 `b6244022` 준비 완료 및 활성 트래픽 100%를 확인했다. 일반 Chrome에서 공개 `version.json`이 `cursordash-20261110-cloudflare-62c7d31-audio70`과 Brotli 설정을 표시했다. 자동 HTTP 전체 파일 해시 대조는 Cloudflare 403 코드 1010으로 BLOCKED다. 게임 실행과 폰 완주는 NOT_RUN이다.

사용자는 2026-11-10에 기존 `gh-pages`에 강의 과제용 `web/`과 `wrangler.jsonc`를 추가해 푸시하도록 승인했다. `main`의 게임 소스 기준은 기존 공개판과 같은 `62c7d31`이다. `main` 원격은 `ad6a2c6`이다. 기존 공개 주소는 https://edan2251.github.io/renewal_CursorDash/ 이며 `gh-pages` 루트의 기존 파일 25개는 새 커밋에서 Git blob까지 모두 같다.

기존 공개판의 빌드 입력 1,680개를 해시 확인 후 별도 Unity 프로젝트로 복사했다. Unity 6000.3.23f1 배치 모드에서 기존 등록 씬을 사용해 Brotli와 Decompression Fallback을 켜고 빌드했다. 첫 빌드의 `.data`가 27,348,067바이트로 25 MiB를 넘었다. 배포용 사본에서만 `bensound-summer`, `bensound-inspire`, `flameMapBGM`의 Web 오디오 품질을 1.00에서 0.70으로 낮춰 다시 빌드했다. 원본 프로젝트 1,680개 입력의 해시는 작업 전과 같다. 첫 빌드와 재빌드의 압축 WASM 및 프레임워크 SHA256도 같다.

| 비교 항목 | 기존 GitHub Pages | Brotli만 적용 | Brotli와 Web 배경음 품질 70% |
|---|---:|---:|---:|
| `.data` | 38,233,238 B | 27,348,067 B | 24,970,939 B |
| `.wasm` | 43,913,844 B | 8,011,242 B | 8,011,242 B |
| `.framework.js` | 476,386 B | 79,004 B | 79,004 B |
| 로더 | 26,983 B | 117,894 B | 117,894 B |
| 폴더 파일 합계 | 86,877,438 B | 39,783,051 B | 37,406,264 B |

폴더 합계는 기존 Git blob, 최초 로컬 산출물, 최종 배포 Git blob을 각각 합산한 값이다. 브라우저 실측 전송량과 별도로 기록한다. 최종 최대 파일은 23.81 MiB이며, 24개 `web/` 파일 전부 25 MiB 이하다. Build Report의 사운드는 13.8 MB에서 11.5 MB로 줄었다. 최종 빌드는 오류 0건, 기존 넥서스 셰이더 GLES3 경고 1건, 215.339초다. 최초 빌드와 최종 빌드의 카테고리별 수치와 상위 에셋은 각각 `unity-webgl.log` 및 `unity-webgl-audio70.log`의 `Uncompressed usage by category` 아래에 있다.

- **PASS**. `gh-pages` `033d6c0b424ce26546457335883227665a31dfc3` 푸시 및 원격 SHA 확인. `web/` 파일 24개와 `wrangler.jsonc` 한 개만 추가했다. 압축 WASM·데이터·프레임워크 세 파일의 Brotli 해제, 헤더, HTML 참조 및 파일 크기를 확인했다.
- **PASS**. 기존 GitHub Pages 주소의 기존 파일 25개 HTTP 200 및 SHA256 일치. 새 커밋의 GitHub Pages 작업은 build 성공 후 deploy 진행 중이었다. [Pages 실행 42780739390](https://github.com/edan2251/renewal_CursorDash/actions/runs/42780739390). 새 `/web/`의 GitHub Pages 반영은 검증하지 않았다. Cloudflare는 GitHub 브랜치에서 직접 읽는다.
- **NOT_RUN**. 브라우저 게임 실행, 폰에서 한 판 완주, 로딩 시간 및 배경음 청감 확인은 사용자 검수 단계다.

작업 기록은 `D:/renewal_CursorDash/Builds/LocalDevPreview/cloudflare-assignment-20261110/`의 빌드 로그, `brotli-baseline.json`, `build-result.json`, `comparison.json`, `verification-committed.json`에 있다. 상세 파일별 용량과 해시는 검증 JSON에 기록했다.

Cloudflare Worker 이름은 `cursordash`, Production branch는 `gh-pages`, Root directory는 기본값, Build command는 빈칸이다. 실제 Deploy command는 브랜치·커밋·경로를 출력하고 `npx wrangler deploy --config ./wrangler.jsonc`를 실행한다. `wrangler.jsonc`의 `assets.directory`가 `./web`이다. 다음 작업은 사용자가 `workers.dev` 주소에서 폰으로 로딩과 한 판을 확인하는 것이다.
