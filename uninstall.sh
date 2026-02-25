#!/usr/bin/env bash
set -euo pipefail

# =============================================================================
# PNMeshView - Ubuntu Uninstall Script
# Removes the app, menu entry, MIME types, and default associations.
# Usage: sudo bash uninstall.sh
# =============================================================================

APP_NAME="pnmeshview"
APP_DISPLAY_NAME="PNMeshView"
INSTALL_DIR="/opt/${APP_NAME}"
DESKTOP_FILE="/usr/share/applications/${APP_NAME}.desktop"
MIME_XML="/usr/share/mime/packages/${APP_NAME}.xml"
ICON_FILE="/usr/share/icons/hicolor/scalable/apps/${APP_NAME}.svg"
SYMLINK="/usr/local/bin/${APP_NAME}"

# --- Check root ---
if [[ $EUID -ne 0 ]]; then
    echo "❌ This script must be run as root (use sudo)."
    exit 1
fi

echo "🗑️  Uninstalling ${APP_DISPLAY_NAME}..."
echo ""

# --- Remove default associations ---
echo "⭐ Removing default associations..."
MIMEAPPS="/usr/share/applications/mimeapps.list"
if [[ -f "${MIMEAPPS}" ]]; then
    sed -i '/^model\/stl=pnmeshview\.desktop$/d' "${MIMEAPPS}" 2>/dev/null || true
    sed -i '/^model\/obj=pnmeshview\.desktop$/d' "${MIMEAPPS}" 2>/dev/null || true
    sed -i '/^application\/x-ply=pnmeshview\.desktop$/d' "${MIMEAPPS}" 2>/dev/null || true
fi

# Also clean up user-level config
if [[ -n "${SUDO_USER:-}" ]]; then
    SUDO_HOME=$(eval echo "~${SUDO_USER}")
    USER_MIMEAPPS="${SUDO_HOME}/.config/mimeapps.list"
    if [[ -f "${USER_MIMEAPPS}" ]]; then
        sed -i '/^model\/stl=pnmeshview\.desktop$/d' "${USER_MIMEAPPS}" 2>/dev/null || true
        sed -i '/^model\/obj=pnmeshview\.desktop$/d' "${USER_MIMEAPPS}" 2>/dev/null || true
        sed -i '/^application\/x-ply=pnmeshview\.desktop$/d' "${USER_MIMEAPPS}" 2>/dev/null || true
    fi
fi
echo "   ✅ Associations removed"

# --- Remove files ---
echo "📂 Removing installed files..."

[[ -L "${SYMLINK}" ]] && rm -f "${SYMLINK}" && echo "   ✅ Removed symlink"
[[ -f "${DESKTOP_FILE}" ]] && rm -f "${DESKTOP_FILE}" && echo "   ✅ Removed desktop entry"
[[ -f "${MIME_XML}" ]] && rm -f "${MIME_XML}" && echo "   ✅ Removed MIME types"
[[ -f "${ICON_FILE}" ]] && rm -f "${ICON_FILE}" && echo "   ✅ Removed icon"
[[ -d "${INSTALL_DIR}" ]] && rm -rf "${INSTALL_DIR}" && echo "   ✅ Removed ${INSTALL_DIR}"

# --- Update caches ---
echo "🔄 Updating system caches..."
update-mime-database /usr/share/mime 2>/dev/null || true
update-desktop-database /usr/share/applications 2>/dev/null || true
if command -v gtk-update-icon-cache &>/dev/null; then
    gtk-update-icon-cache -f -t /usr/share/icons/hicolor 2>/dev/null || true
fi
echo "   ✅ Caches updated"

echo ""
echo "═══════════════════════════════════════════════════════════"
echo "  ✅ ${APP_DISPLAY_NAME} uninstalled successfully!"
echo "═══════════════════════════════════════════════════════════"
echo ""
