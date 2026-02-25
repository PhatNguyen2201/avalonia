#!/usr/bin/env bash
set -euo pipefail

# =============================================================================
# PNMeshView - Ubuntu Install Script
# Installs the app, adds to application menu, registers MIME types,
# sets as default app for STL files.
# Usage: sudo bash install.sh
# =============================================================================

APP_NAME="pnmeshview"
APP_DISPLAY_NAME="PNMeshView"
INSTALL_DIR="/opt/${APP_NAME}"
DESKTOP_FILE="/usr/share/applications/${APP_NAME}.desktop"
MIME_XML="/usr/share/mime/packages/${APP_NAME}.xml"
ICON_DIR="/usr/share/icons/hicolor/scalable/apps"
ICON_FILE="${ICON_DIR}/${APP_NAME}.svg"
SYMLINK="/usr/local/bin/${APP_NAME}"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_DIR="${SCRIPT_DIR}/src/PNMeshView"

# --- Check root ---
if [[ $EUID -ne 0 ]]; then
    echo "❌ This script must be run as root (use sudo)."
    exit 1
fi

# --- Check dotnet ---
if ! command -v dotnet &>/dev/null; then
    echo "❌ dotnet SDK not found. Please install .NET SDK first."
    exit 1
fi

echo "🚀 Installing ${APP_DISPLAY_NAME}..."
echo ""

# =============================================================================
# Step 1: Publish the application (self-contained for linux-x64)
# =============================================================================
echo "📦 Publishing application..."
TEMP_PUBLISH_DIR=$(sudo -u "${SUDO_USER:-$USER}" mktemp -d)
sudo -u "${SUDO_USER:-$USER}" dotnet publish "${PROJECT_DIR}/PNMeshView.csproj" \
    -c Release \
    -r linux-x64 \
    --self-contained true \
    -o "${TEMP_PUBLISH_DIR}" \
    -p:PublishSingleFile=false \
    -p:DebugType=none \
    -p:DebugSymbols=false

# Copy published files to install dir (requires root)
rm -rf "${INSTALL_DIR}"
mkdir -p "${INSTALL_DIR}"
cp -a "${TEMP_PUBLISH_DIR}/." "${INSTALL_DIR}/"
rm -rf "${TEMP_PUBLISH_DIR}"

chmod +x "${INSTALL_DIR}/PNMeshView"
echo "   ✅ Published to ${INSTALL_DIR}"

# =============================================================================
# Step 2: Create SVG icon
# =============================================================================
echo "🎨 Creating application icon..."
mkdir -p "${ICON_DIR}"

cat > "${INSTALL_DIR}/${APP_NAME}.svg" << 'SVGEOF'
<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 256" width="256" height="256">
  <defs>
    <linearGradient id="bg" x1="0%" y1="0%" x2="100%" y2="100%">
      <stop offset="0%" style="stop-color:#6366f1"/>
      <stop offset="100%" style="stop-color:#8b5cf6"/>
    </linearGradient>
    <linearGradient id="top" x1="0%" y1="0%" x2="0%" y2="100%">
      <stop offset="0%" style="stop-color:#c4b5fd"/>
      <stop offset="100%" style="stop-color:#a78bfa"/>
    </linearGradient>
    <linearGradient id="left" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" style="stop-color:#7c3aed"/>
      <stop offset="100%" style="stop-color:#8b5cf6"/>
    </linearGradient>
    <linearGradient id="right" x1="0%" y1="0%" x2="100%" y2="0%">
      <stop offset="0%" style="stop-color:#6d28d9"/>
      <stop offset="100%" style="stop-color:#5b21b6"/>
    </linearGradient>
  </defs>
  <!-- Background rounded square -->
  <rect x="8" y="8" width="240" height="240" rx="48" fill="url(#bg)"/>
  <!-- 3D Cube - Top face -->
  <polygon points="128,60 192,95 128,130 64,95" fill="url(#top)" opacity="0.95"/>
  <!-- 3D Cube - Left face -->
  <polygon points="64,95 128,130 128,196 64,161" fill="url(#left)" opacity="0.9"/>
  <!-- 3D Cube - Right face -->
  <polygon points="192,95 128,130 128,196 192,161" fill="url(#right)" opacity="0.85"/>
  <!-- Edge highlights -->
  <line x1="128" y1="60" x2="128" y2="130" stroke="white" stroke-width="1.5" opacity="0.3"/>
  <line x1="128" y1="130" x2="128" y2="196" stroke="white" stroke-width="1" opacity="0.15"/>
  <line x1="64" y1="95" x2="128" y2="130" stroke="white" stroke-width="1" opacity="0.2"/>
  <line x1="192" y1="95" x2="128" y2="130" stroke="white" stroke-width="1" opacity="0.2"/>
</svg>
SVGEOF

cp "${INSTALL_DIR}/${APP_NAME}.svg" "${ICON_FILE}"
echo "   ✅ Icon installed"

# =============================================================================
# Step 3: Create symlink
# =============================================================================
echo "🔗 Creating command symlink..."
ln -sf "${INSTALL_DIR}/PNMeshView" "${SYMLINK}"
echo "   ✅ Symlink: ${SYMLINK}"

# =============================================================================
# Step 4: Create .desktop file
# =============================================================================
echo "📋 Creating desktop entry..."
cat > "${DESKTOP_FILE}" << EOF
[Desktop Entry]
Version=1.0
Type=Application
Name=${APP_DISPLAY_NAME}
GenericName=3D Model Viewer
Comment=View and inspect 3D models (STL, OBJ, PLY)
Exec=${INSTALL_DIR}/PNMeshView %f
Icon=${APP_NAME}
Terminal=false
Categories=Graphics;3DGraphics;Viewer;
MimeType=model/stl;model/obj;application/x-ply;
StartupNotify=true
StartupWMClass=PNMeshView
Keywords=3D;STL;OBJ;PLY;model;viewer;mesh;
EOF
echo "   ✅ Desktop entry created"

# =============================================================================
# Step 5: Register MIME types
# =============================================================================
echo "📝 Registering MIME types..."
cat > "${MIME_XML}" << 'EOF'
<?xml version="1.0" encoding="UTF-8"?>
<mime-info xmlns="http://www.freedesktop.org/standards/shared-mime-info">

  <mime-type type="model/stl">
    <comment>STL 3D model</comment>
    <comment xml:lang="vi">Mô hình 3D STL</comment>
    <glob pattern="*.stl"/>
    <glob pattern="*.STL"/>
  </mime-type>

  <mime-type type="model/obj">
    <comment>OBJ 3D model</comment>
    <comment xml:lang="vi">Mô hình 3D OBJ</comment>
    <glob pattern="*.obj"/>
    <glob pattern="*.OBJ"/>
  </mime-type>

  <mime-type type="application/x-ply">
    <comment>PLY 3D model</comment>
    <comment xml:lang="vi">Mô hình 3D PLY</comment>
    <glob pattern="*.ply"/>
    <glob pattern="*.PLY"/>
  </mime-type>

</mime-info>
EOF
echo "   ✅ MIME types registered"

# =============================================================================
# Step 6: Update system caches
# =============================================================================
echo "🔄 Updating system caches..."
update-mime-database /usr/share/mime 2>/dev/null || true
update-desktop-database /usr/share/applications 2>/dev/null || true
if command -v gtk-update-icon-cache &>/dev/null; then
    gtk-update-icon-cache -f -t /usr/share/icons/hicolor 2>/dev/null || true
fi
echo "   ✅ Caches updated"

# =============================================================================
# Step 7: Set as default app for STL files
# =============================================================================
echo "⭐ Setting as default application for STL files..."
# Set for all users via mimeapps.list
MIMEAPPS="/usr/share/applications/mimeapps.list"
# Create or append to the file
if [[ -f "${MIMEAPPS}" ]]; then
    # Remove existing entries for our MIME types if any
    sed -i '/^model\/stl=/d' "${MIMEAPPS}" 2>/dev/null || true
    sed -i '/^model\/obj=/d' "${MIMEAPPS}" 2>/dev/null || true
    sed -i '/^application\/x-ply=/d' "${MIMEAPPS}" 2>/dev/null || true
    # Ensure [Default Applications] section exists
    if ! grep -q '^\[Default Applications\]' "${MIMEAPPS}"; then
        echo "" >> "${MIMEAPPS}"
        echo "[Default Applications]" >> "${MIMEAPPS}"
    fi
else
    echo "[Default Applications]" > "${MIMEAPPS}"
fi

# Add our defaults
sed -i '/^\[Default Applications\]/a model/stl=pnmeshview.desktop' "${MIMEAPPS}"
sed -i '/^\[Default Applications\]/a model/obj=pnmeshview.desktop' "${MIMEAPPS}"
sed -i '/^\[Default Applications\]/a application/x-ply=pnmeshview.desktop' "${MIMEAPPS}"

# Also set for the current user
if [[ -n "${SUDO_USER:-}" ]]; then
    SUDO_HOME=$(eval echo "~${SUDO_USER}")
    USER_MIMEAPPS="${SUDO_HOME}/.config/mimeapps.list"
    mkdir -p "${SUDO_HOME}/.config"
    
    if [[ -f "${USER_MIMEAPPS}" ]]; then
        sed -i '/^model\/stl=/d' "${USER_MIMEAPPS}" 2>/dev/null || true
        sed -i '/^model\/obj=/d' "${USER_MIMEAPPS}" 2>/dev/null || true
        sed -i '/^application\/x-ply=/d' "${USER_MIMEAPPS}" 2>/dev/null || true
        if ! grep -q '^\[Default Applications\]' "${USER_MIMEAPPS}"; then
            echo "" >> "${USER_MIMEAPPS}"
            echo "[Default Applications]" >> "${USER_MIMEAPPS}"
        fi
    else
        echo "[Default Applications]" > "${USER_MIMEAPPS}"
    fi
    
    sed -i '/^\[Default Applications\]/a model/stl=pnmeshview.desktop' "${USER_MIMEAPPS}"
    sed -i '/^\[Default Applications\]/a model/obj=pnmeshview.desktop' "${USER_MIMEAPPS}"
    sed -i '/^\[Default Applications\]/a application/x-ply=pnmeshview.desktop' "${USER_MIMEAPPS}"
    chown "${SUDO_USER}:${SUDO_USER}" "${USER_MIMEAPPS}"
fi

echo "   ✅ Default associations set"

# =============================================================================
# Done!
# =============================================================================
echo ""
echo "═══════════════════════════════════════════════════════════"
echo "  ✅ ${APP_DISPLAY_NAME} installed successfully!"
echo "═══════════════════════════════════════════════════════════"
echo ""
echo "  📂 Install location:  ${INSTALL_DIR}"
echo "  🖥️  Command:           ${APP_NAME}"
echo "  📋 Desktop entry:     ${DESKTOP_FILE}"
echo "  📝 MIME types:        STL, OBJ, PLY registered"
echo "  ⭐ Default for:       .stl files"
echo ""
echo "  You can now:"
echo "    • Find '${APP_DISPLAY_NAME}' in your application menu"
echo "    • Right-click any .stl/.obj/.ply → Open With → ${APP_DISPLAY_NAME}"
echo "    • Double-click .stl files to open directly"
echo "    • Run from terminal: ${APP_NAME} <file.stl>"
echo ""
echo "  To uninstall: sudo bash $(dirname "$0")/uninstall.sh"
echo ""
