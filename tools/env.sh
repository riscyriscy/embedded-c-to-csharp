# Source this file from the repository root: . tools/env.sh
export DOTNET_NOLOGO=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export BUILD_DIR="${BUILD_DIR:-$REPO_ROOT/build}"
# Where the native libraries end up, so the DllImport resolver can find them
export FIDUS_NATIVE_DIR="$BUILD_DIR/native"
export FIDUS_VECTORS="$REPO_ROOT/vectors"
