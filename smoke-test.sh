#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TMP_DIR="$(mktemp -d)"
cleanup() {
  rm -rf "$TMP_DIR"
  docker compose -f "$ROOT_DIR/docker-compose.yml" down >/dev/null 2>&1 || true
}
trap cleanup EXIT

docker compose -f "$ROOT_DIR/docker-compose.yml" up -d --build

printf 'pdf utility smoke test\n' > "$TMP_DIR/input.txt"
cat > "$TMP_DIR/metadata.xml" <<'XML'
<?xml version="1.0" encoding="UTF-8"?>
<metadata>
  <source>smoke-test</source>
</metadata>
XML

docker compose -f "$ROOT_DIR/docker-compose.yml" run --rm \
  -v "$TMP_DIR:/work" \
  --entrypoint soffice \
  pdfutility-api \
  --headless --convert-to pdf --outdir /work /work/input.txt >/dev/null

docker compose -f "$ROOT_DIR/docker-compose.yml" run --rm \
  -v "$TMP_DIR:/work" \
  --entrypoint qpdf \
  pdfutility-api \
  --force-version=1.4 /work/input.pdf /work/input-1.4.pdf >/dev/null

curl -sS -X POST \
  -F "file=@$TMP_DIR/input-1.4.pdf;type=application/pdf" \
  -F "xml=@$TMP_DIR/metadata.xml;type=application/xml" \
  "http://localhost:8080/convert" \
  --output "$TMP_DIR/output-1.7.pdf"

HEADER="$(head -c 8 "$TMP_DIR/output-1.7.pdf")"
if [[ "$HEADER" != "%PDF-1.7" ]]; then
  echo "Smoke test failed: expected %PDF-1.7 header, got '$HEADER'"
  exit 1
fi

ATTACHMENTS="$(docker compose -f "$ROOT_DIR/docker-compose.yml" run --rm \
  -v "$TMP_DIR:/work" \
  --entrypoint qpdf \
  pdfutility-api \
  --list-attachments /work/output-1.7.pdf)"

if ! grep -q "metadata.xml" <<< "$ATTACHMENTS"; then
  echo "Smoke test failed: XML attachment metadata.xml not found in output PDF"
  echo "$ATTACHMENTS"
  exit 1
fi

echo "Smoke test passed: output PDF header is $HEADER and XML attachment is embedded"
