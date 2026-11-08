# Gemini(agy) 연동 규칙 전역 적용

## 작업 내용
- Antigravity CLI `agy`의 print 모드(`-p`)로 Claude Code가 Gemini에게 의견을 받을 수 있는지 테스트했다.
  - `agy -p "..." --mode plan --model gemini-3.8-flash-high` → 정상 응답
  - `agy -p "..." --mode plan --model gemini-4-argon-high` → 정상 응답
- 전역 `~/.claude/CLAUDE.md`에 "Gemini 의견 받기" 규칙을 추가했다.
  - 중요한 작업은 `gemini-4-argon-high`, 일반 작업은 `gemini-3.8-flash-high`를 쓴다.
  - `--mode plan`으로 파일 수정을 막고, `--dangerously-skip-permissions`는 쓰지 않는다.

## 참고
- 프로젝트 파일은 바꾸지 않았다. 이 문서만 새로 만들었다.
- 사용량이 Gemini 구독 한도에서 빠지는지는 확인하지 않았다.

## 추가 작업: 모델 변경과 리뷰 흐름
- 중요한 작업용 모델을 `gemini-4-argon-high`에서 `gemini-4-argon-medium`으로 바꿨다.
- 전역 CLAUDE.md에 "구현 리뷰 흐름"을 추가했다.
  - Claude가 구현하고, Gemini가 리뷰하고, Claude가 리뷰를 다시 검토한다.
  - 지적마다 반영 / 기각 / 보류와 이유를 남긴다.
  - 리뷰와 반영은 각각 1회로 끝낸다. 의견이 갈리면 사용자가 정한다.
  - 작은 변경은 리뷰를 건너뛴다.
- `gemini-4-argon-medium`은 따로 호출 테스트를 하지 않았다.

## 추가 작업: 한도 초과 시 대체 모델
- `gemini-4-argon-medium`이 한도 초과로 실패하면 `gemini-3.8-flash-high`로 다시 보내고, 대체 모델을 썼다고 알리도록 전역 규칙에 추가했다.
- 한도 초과 때 `agy`가 실제로 어떤 오류 문구를 내는지는 확인하지 않았다.

## 추가 작업: Gemini 규칙 전체 제거
- 전역 CLAUDE.md에서 "Gemini 의견 받기"와 "구현 리뷰 흐름" 섹션을 모두 뺐다. "공통 규칙"만 남았다.
- 이유: 대화창 없는 `agy -p` 실행에서는 Gemini가 명령이나 파일 읽기를 하지 못했다. plan 모드를 빼도 같았고, `--mode auto`는 Claude Code auto 모드 안전 검사에 막혔다. 정리 방향이 정해질 때까지 규칙을 빼 두기로 했다.
- 알게 된 점(다시 넣을 때 참고):
  - 리뷰할 diff나 코드는 질문에 직접 넣어야 한다.
  - 긴 질문은 PowerShell에서 따옴표가 깨지므로 Bash에서 `agy -p="..."` 형식으로 넘긴다.
