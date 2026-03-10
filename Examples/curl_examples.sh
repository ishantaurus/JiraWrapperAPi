#!/usr/bin/env bash
# =============================================================================
# Jira Wrapper API – cURL Usage Examples
#
# Prerequisites:
#   - curl installed
#   - jq installed (for pretty-printing JSON)
#   - Set the three variables below before running
# =============================================================================

BASE_URL="https://localhost:44300"   # Your deployed Jira Wrapper API URL
API_KEY="your-wrapper-api-secret-key"   # ApiKey value from Web.config
PROJECT_KEY="MYPROJ"                     # A valid Jira project key

# Common header used in all requests
AUTH_HEADER="X-Api-Key: ${API_KEY}"

echo ""
echo "============================================================"
echo " Example 1: Get a single issue by key"
echo "============================================================"
curl -s -X GET \
  "${BASE_URL}/api/jira/issues/${PROJECT_KEY}-1" \
  -H "${AUTH_HEADER}" \
  -H "Accept: application/json" | jq .

echo ""
echo "============================================================"
echo " Example 2: Search issues with a JQL query (URL-encoded)"
echo " JQL: project = MYPROJ AND status = 'In Progress'"
echo "============================================================"
JQL="project = ${PROJECT_KEY} AND status = \"In Progress\" ORDER BY created DESC"
ENCODED_JQL=$(python3 -c "import urllib.parse; print(urllib.parse.quote('${JQL}'))")

curl -s -X GET \
  "${BASE_URL}/api/jira/issues/search?jql=${ENCODED_JQL}&maxResults=10&startAt=0" \
  -H "${AUTH_HEADER}" \
  -H "Accept: application/json" | jq '{total: .total, count: (.issues | length), keys: [.issues[].key]}'

echo ""
echo "============================================================"
echo " Example 3: Search with field filtering (smaller payload)"
echo "============================================================"
JQL2="project = ${PROJECT_KEY} AND issuetype = Bug"
ENCODED_JQL2=$(python3 -c "import urllib.parse; print(urllib.parse.quote('${JQL2}'))")

curl -s -X GET \
  "${BASE_URL}/api/jira/issues/search?jql=${ENCODED_JQL2}&maxResults=5&fields=summary,status,priority" \
  -H "${AUTH_HEADER}" \
  -H "Accept: application/json" | jq '.issues[] | {key: .key, summary: .summary, status: .status, priority: .priority}'

echo ""
echo "============================================================"
echo " Example 4: Get all issues for a project (first page)"
echo "============================================================"
curl -s -X GET \
  "${BASE_URL}/api/jira/projects/${PROJECT_KEY}/issues?maxResults=20&startAt=0" \
  -H "${AUTH_HEADER}" \
  -H "Accept: application/json" | jq '{total: .total, issues: [.issues[] | {key: .key, status: .status, summary: .summary}]}'

echo ""
echo "============================================================"
echo " Example 5: Get project issues with additional JQL filter"
echo " Filter: High-priority To Do issues"
echo "============================================================"
EXTRA_JQL="status = \"To Do\" AND priority = High"
ENCODED_EXTRA=$(python3 -c "import urllib.parse; print(urllib.parse.quote('${EXTRA_JQL}'))")

curl -s -X GET \
  "${BASE_URL}/api/jira/projects/${PROJECT_KEY}/issues?additionalJql=${ENCODED_EXTRA}&maxResults=10" \
  -H "${AUTH_HEADER}" \
  -H "Accept: application/json" | jq '{total: .total, issues: [.issues[] | {key: .key, priority: .priority, summary: .summary}]}'

echo ""
echo "============================================================"
echo " Example 6: Missing API key → expect 401 Unauthorized"
echo "============================================================"
curl -s -o /dev/null -w "HTTP Status: %{http_code}\n" -X GET \
  "${BASE_URL}/api/jira/issues/${PROJECT_KEY}-1"

echo ""
echo "============================================================"
echo " Swagger UI is available at:"
echo "   ${BASE_URL}/swagger"
echo "============================================================"
