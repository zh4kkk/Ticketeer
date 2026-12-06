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
command -v curl >/dev/null
command -v jq >/dev/null

login_payload="$(jq -n --arg login "$TICKETEER_ADMIN_LOGIN" --arg password "$TICKETEER_ADMIN_PASSWORD" \
  '{login: $login, password: $password}')"
token="$(curl --fail-with-body --silent --show-error \
  -H 'Content-Type: application/json' -d "$login_payload" "$api_base/api/auth/login" | jq -er '.token')"

api_get() {
  curl --fail-with-body --silent --show-error -H "Authorization: Bearer $token" "$api_base$1"
}

api_post() {
  curl --fail-with-body --silent --show-error -H "Authorization: Bearer $token" \
    -H 'Content-Type: application/json' -d "$2" "$api_base$1"
}

if api_get /api/users | jq -e 'any(.[]; .login | startswith("demo."))' >/dev/null || \
   api_get /api/topics | jq -e 'any(.[]; .name | startswith("Демо: "))' >/dev/null; then
  echo "Demo markers already exist. Existing data was not changed." >&2
  exit 3
fi

group_one="$(api_post /api/groups '{"name":"Демо: Северный участок"}' | jq -er '.id')"
group_two="$(api_post /api/groups '{"name":"Демо: Южный участок"}' | jq -er '.id')"

create_cashier() {
  local login="$1" full_name="$2" group_id="$3"
  local payload
  payload="$(jq -n --arg login "$login" --arg fullName "$full_name" \
    --arg password "$TICKETEER_DEMO_PASSWORD" --argjson groupId "$group_id" \
    '{login: $login, fullName: $fullName, password: $password, groupId: $groupId}')"
  api_post /api/users "$payload" >/dev/null
}

create_cashier demo.cashier1 "Демо Кассир Один" "$group_one"
create_cashier demo.cashier2 "Демо Кассир Два" "$group_one"
create_cashier demo.cashier3 "Демо Кассир Три" "$group_two"

topic_ids=()
for name in "Навигация по интерфейсу" "Учебные операции" "Обслуживание пассажиров"; do
  topic_ids+=("$(api_post /api/topics "$(jq -n --arg name "Демо: $name" \
    --arg description 'Вымышленный раздел для локальной демонстрации Ticketeer.' \
    '{name: $name, description: $description}')" | jq -er '.id')")
done

question_ids=()
for number in $(seq 1 25); do
  topic_index=$(((number - 1) % 3))
  payload="$(jq -n --argjson topicId "${topic_ids[$topic_index]}" --arg number "$number" \
    '{topicId: $topicId,
      text: ("Демонстрационный вопрос " + $number + ". Какой вариант отмечен как учебный правильный ответ?"),
      answerOptions: [
        {text: ("Демо-вариант A для вопроса " + $number), isCorrect: true},
        {text: ("Демо-вариант B для вопроса " + $number), isCorrect: false},
        {text: ("Демо-вариант C для вопроса " + $number), isCorrect: false}
      ]}')"
  question_ids+=("$(api_post /api/questions "$payload" | jq -er '.id')")
done

create_material() {
  local endpoint="$1" title="$2" description="$3"; shift 3
  local ids_json payload
  ids_json="$(printf '%s\n' "$@" | jq -Rsc 'split("\n")[:-1] | map(tonumber)')"
  payload="$(jq -n --arg title "$title" --arg description "$description" --argjson questionIds "$ids_json" \
    '{title: $title, description: $description, questionIds: $questionIds}')"
  api_post "$endpoint" "$payload" >/dev/null
}

create_material /api/tickets "Демо: Билет 1" "Вымышленный материал для проверки интерфейса." "${question_ids[@]:0:5}"
create_material /api/tickets "Демо: Билет 2" "Вымышленный материал для проверки интерфейса." "${question_ids[@]:5:5}"
create_material /api/tickets "Демо: Билет 3" "Вымышленный материал для проверки интерфейса." "${question_ids[@]:10:5}"
create_material /api/tickets "Демо: Билет 4" "Вымышленный материал для проверки интерфейса." "${question_ids[@]:15:5}"
create_material /api/exams "Демо: Экзамен 1" "Вымышленный экзамен из 10 вопросов." "${question_ids[@]:0:10}"
create_material /api/exams "Демо: Экзамен 2" "Вымышленный экзамен из 10 вопросов." "${question_ids[@]:10:10}"

echo "Demo data loaded: 2 groups, 3 cashiers, 3 topics, 25 questions, 4 tickets and 2 exams."
