#!/usr/bin/env bash
# codex-devret.sh — Claude Code'dan Codex CLI'ye alt görev devretme wrapper'ı.
# Kullanım: codex-devret.sh "<hedef-klasör>" "<görev metni>"
set -euo pipefail

if [ "$#" -lt 2 ]; then
  echo "Kullanım: $0 <hedef-klasör> <görev-metni>" >&2
  exit 1
fi

TARGET_DIR="$1"
shift
TASK="$*"

if ! command -v codex >/dev/null 2>&1; then
  echo "HATA: 'codex' komutu bulunamadı. Codex CLI kurulu ve PATH'te olmalı." >&2
  exit 1
fi

if [ ! -d "$TARGET_DIR" ]; then
  echo "HATA: hedef klasör yok: $TARGET_DIR" >&2
  exit 1
fi

# Görev [DEVREDİLEN GÖREV] etiketiyle başlamıyorsa otomatik ekle.
case "$TASK" in
  "[DEVREDİLEN GÖREV]"*) : ;;
  *) TASK="[DEVREDİLEN GÖREV] $TASK" ;;
esac

LOG_DIR="$TARGET_DIR/.codex-devir-log"
mkdir -p "$LOG_DIR"
STAMP="$(date +%Y-%m-%d-%H%M%S)"
LOG_FILE="$LOG_DIR/$STAMP.md"

{
  echo "# Codex'e Devir — $STAMP"
  echo ""
  echo "**Klasör:** $TARGET_DIR"
  echo "**Görev:** $TASK"
  echo ""
  echo "## Codex çıktısı"
  echo ""
} > "$LOG_FILE"

echo ">> Codex'e devrediliyor: $TARGET_DIR" >&2

codex exec \
  --sandbox workspace-write \
  --skip-git-repo-check \
  -C "$TARGET_DIR" \
  "$TASK" 2>&1 | tee -a "$LOG_FILE"

{
  echo ""
  echo "## git diff --stat"
} >> "$LOG_FILE"

if git -C "$TARGET_DIR" rev-parse --is-inside-work-tree >/dev/null 2>&1; then
  git -C "$TARGET_DIR" diff --stat -- . | tee -a "$LOG_FILE"
else
  echo "(git repo değil, diff atlandı)" | tee -a "$LOG_FILE"
fi

{
  echo ""
  echo ">> Log: $LOG_FILE"
  echo ">> UYARI: Codex'in yaptığını körü körüne güvenme — git diff'i incele."
} >&2
