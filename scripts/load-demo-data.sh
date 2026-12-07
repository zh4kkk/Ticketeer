#!/usr/bin/env bash
set -euo pipefail

api_base="${TICKETEER_API_URL:-http://localhost:5046}"
: "${TICKETEER_ADMIN_LOGIN:?Set TICKETEER_ADMIN_LOGIN}"
: "${TICKETEER_ADMIN_PASSWORD:?Set TICKETEER_ADMIN_PASSWORD}"
: "${TICKETEER_DEMO_PASSWORD:?Set TICKETEER_DEMO_PASSWORD (at least 8 characters)}"

if ((${#TICKETEER_DEMO_PASSWORD} < 8)); then
  echo "TICKETEER_DEMO_PASSWORD must contain at least 8 characters." >&2
  exit 2
fi
demo_password_bytes="$(LC_ALL=C printf '%s' "$TICKETEER_DEMO_PASSWORD" | wc -c)"
demo_password_bytes="${demo_password_bytes//[[:space:]]/}"
if ((demo_password_bytes > 72)); then
  echo "TICKETEER_DEMO_PASSWORD cannot exceed 72 UTF-8 bytes because of BCrypt limits." >&2
  exit 2
fi

command -v curl >/dev/null
command -v jq >/dev/null

fail() {
  echo "$1" >&2
  exit "${2:-1}"
}

login_payload="$(jq -n --arg login "$TICKETEER_ADMIN_LOGIN" --arg password "$TICKETEER_ADMIN_PASSWORD" \
  '{login: $login, password: $password}')"
login_response="$(curl --fail-with-body --silent --show-error \
  -H 'Content-Type: application/json' -d "$login_payload" "$api_base/api/auth/login")"
token="$(jq -er 'if type == "object" and (.token | type == "string") and (.token | length > 0) then .token else error("missing token") end' \
  <<<"$login_response")" || fail "The login response is not valid JSON with a token."

api_get() {
  curl --fail-with-body --silent --show-error -H "Authorization: Bearer $token" "$api_base$1"
}

api_post() {
  curl --fail-with-body --silent --show-error -H "Authorization: Bearer $token" \
    -H 'Content-Type: application/json' -d "$2" "$api_base$1"
}

load_collection() {
  local variable_name="$1" endpoint="$2" response
  response="$(api_get "$endpoint")"
  jq -e 'type == "array"' <<<"$response" >/dev/null || \
    fail "GET $endpoint returned JSON in an unexpected format."
  printf -v "$variable_name" '%s' "$response"
}

post_once() {
  local endpoint="$1" payload="$2" response
  if ! response="$(api_post "$endpoint" "$payload")"; then
    fail "POST $endpoint has an unknown result. The request will not be repeated; rerun the loader to inspect existing demo markers."
  fi
  jq -e 'type == "object" and (.id | type == "number")' <<<"$response" >/dev/null || \
    fail "POST $endpoint returned JSON in an unexpected format. The request will not be repeated."
  printf '%s' "$response"
}

find_unique_id() {
  local collection="$1" field="$2" value="$3" matches count
  matches="$(jq --arg field "$field" --arg value "$value" \
    '[.[] | select(.[$field] == $value)]' <<<"$collection")"
  count="$(jq 'length' <<<"$matches")"
  ((count <= 1)) || fail "More than one existing record matches demo marker '$value'."
  jq -r 'if length == 1 then .[0].id else empty end' <<<"$matches"
}

groups_json=''
users_json=''
topics_json=''
questions_json=''
tickets_json=''
exams_json=''
load_collection groups_json /api/groups
load_collection users_json /api/users
load_collection topics_json /api/topics
load_collection questions_json /api/questions
load_collection tickets_json /api/tickets
load_collection exams_json /api/exams

ensure_group() {
  local name="$1" id response
  id="$(find_unique_id "$groups_json" name "$name")"
  if [[ -n "$id" ]]; then
    echo "Reusing group: $name" >&2
    printf '%s' "$id"
    return
  fi
  response="$(post_once /api/groups "$(jq -n --arg name "$name" '{name: $name}')")"
  jq -r '.id' <<<"$response"
}

group_one="$(ensure_group 'Демо: Северный участок')"
group_two="$(ensure_group 'Демо: Южный участок')"

ensure_cashier() {
  local login="$1" full_name="$2" group_id="$3" id existing payload
  id="$(find_unique_id "$users_json" login "$login")"
  if [[ -n "$id" ]]; then
    existing="$(jq --arg login "$login" '.[] | select(.login == $login)' <<<"$users_json")"
    jq -e --arg fullName "$full_name" --argjson groupId "$group_id" \
      '.fullName == $fullName and .groupId == $groupId and .role == "Cashier"' \
      <<<"$existing" >/dev/null || fail "Existing cashier '$login' does not match the demo definition."
    echo "Reusing cashier: $login" >&2
    return
  fi
  payload="$(jq -n --arg login "$login" --arg fullName "$full_name" \
    --arg password "$TICKETEER_DEMO_PASSWORD" --argjson groupId "$group_id" \
    '{login: $login, fullName: $fullName, password: $password, groupId: $groupId}')"
  post_once /api/users "$payload" >/dev/null
}

ensure_cashier demo.cashier1 "Демо Кассир Один" "$group_one"
ensure_cashier demo.cashier2 "Демо Кассир Два" "$group_one"
ensure_cashier demo.cashier3 "Демо Кассир Три" "$group_two"

ensure_topic() {
  local name="$1" id response payload
  id="$(find_unique_id "$topics_json" name "$name")"
  if [[ -n "$id" ]]; then
    echo "Reusing topic: $name" >&2
    printf '%s' "$id"
    return
  fi
  payload="$(jq -n --arg name "$name" \
    --arg description 'Вымышленный раздел для локальной демонстрации Ticketeer.' \
    '{name: $name, description: $description}')"
  response="$(post_once /api/topics "$payload")"
  jq -r '.id' <<<"$response"
}

topic_ids=()
for name in "Навигация по интерфейсу" "Учебные операции" "Обслуживание пассажиров"; do
  topic_ids+=("$(ensure_topic "Демо: $name")")
done

ensure_question() {
  local number="$1" topic_id="$2" text id payload response existing
  text="Демонстрационный вопрос $number. Какой вариант отмечен как учебный правильный ответ?"
  payload="$(jq -n --argjson topicId "$topic_id" --arg number "$number" \
    '{topicId: $topicId,
      text: ("Демонстрационный вопрос " + $number + ". Какой вариант отмечен как учебный правильный ответ?"),
      answerOptions: [
        {text: ("Демо-вариант A для вопроса " + $number), isCorrect: true},
        {text: ("Демо-вариант B для вопроса " + $number), isCorrect: false},
        {text: ("Демо-вариант C для вопроса " + $number), isCorrect: false}
      ]}')"
  id="$(find_unique_id "$questions_json" text "$text")"
  if [[ -n "$id" ]]; then
    existing="$(api_get "/api/questions/$id")"
    jq -e --argjson expected "$payload" \
      '.topicId == $expected.topicId and .text == $expected.text and
       ([.answerOptions[] | {text, isCorrect}] == $expected.answerOptions)' \
      <<<"$existing" >/dev/null || fail "Existing question '$text' does not match the demo definition."
    echo "Reusing question: $number" >&2
    printf '%s' "$id"
    return
  fi
  response="$(post_once /api/questions "$payload")"
  jq -r '.id' <<<"$response"
}

question_ids=()
for number in $(seq 1 25); do
  topic_index=$(((number - 1) % 3))
  question_ids+=("$(ensure_question "$number" "${topic_ids[$topic_index]}")")
done

ensure_material() {
  local endpoint="$1" collection="$2" title="$3" description="$4"
  shift 4
  local ids_json id payload response existing
  ids_json="$(printf '%s\n' "$@" | jq -Rsc 'split("\n")[:-1] | map(tonumber)')"
  id="$(find_unique_id "$collection" title "$title")"
  if [[ -n "$id" ]]; then
    existing="$(api_get "$endpoint/$id")"
    jq -e --argjson expected "$ids_json" \
      '([.questions | sort_by(.position)[] | .id] == $expected)' \
      <<<"$existing" >/dev/null || fail "Existing material '$title' does not match the demo definition."
    echo "Reusing material: $title" >&2
    return
  fi
  payload="$(jq -n --arg title "$title" --arg description "$description" \
    --argjson questionIds "$ids_json" \
    '{title: $title, description: $description, questionIds: $questionIds}')"
  response="$(post_once "$endpoint" "$payload")"
  jq -e --argjson expected "$ids_json" \
    '([.questions | sort_by(.position)[] | .id] == $expected)' \
    <<<"$response" >/dev/null || fail "Created material '$title' has an unexpected question order."
}

ensure_material /api/tickets "$tickets_json" "Демо: Билет 1" \
  "Вымышленный материал для проверки интерфейса." "${question_ids[@]:0:5}"
ensure_material /api/tickets "$tickets_json" "Демо: Билет 2" \
  "Вымышленный материал для проверки интерфейса." "${question_ids[@]:5:5}"
ensure_material /api/tickets "$tickets_json" "Демо: Билет 3" \
  "Вымышленный материал для проверки интерфейса." "${question_ids[@]:10:5}"
ensure_material /api/tickets "$tickets_json" "Демо: Билет 4" \
  "Вымышленный материал для проверки интерфейса." "${question_ids[@]:15:5}"
ensure_material /api/exams "$exams_json" "Демо: Экзамен 1" \
  "Вымышленный экзамен из 10 вопросов." "${question_ids[@]:0:10}"
ensure_material /api/exams "$exams_json" "Демо: Экзамен 2" \
  "Вымышленный экзамен из 10 вопросов." "${question_ids[@]:10:10}"

echo "Demo data is ready: 2 groups, 3 cashiers, 3 topics, 25 questions, 4 tickets and 2 exams."
