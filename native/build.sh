#!/bin/bash
# Builds the physics library. PHYSX = folder of PhysX 4.1, NDK = Android NDK folder, OUT = scratch folder.
set -e
PHYSX=${PHYSX:-/home/claude/nat/physx/PhysX-4.1}; HB=${HB:-/home/claude/nat/text/hbsrc}; BOX2D=${BOX2D:-/home/claude/nat/box2d}; NDK=${NDK:-/home/claude/nat/ndk/android-ndk-r28c}; OUT=${OUT:-/home/claude/nat/out}; H=$(cd "$(dirname "$0")"; pwd)
# clang checks lane numbers even in branches that are never taken
sed -i 's/vget_low_\(u32\|f32\)(a), index)/vget_low_\1(a), index \& 1)/' $PHYSX/physx/source/foundation/include/unix/neon/PsUnixNeonInlineAoS.h
for t in ${*:-linux arm64-v8a armeabi-v7a}; do
  if [ $t = linux ]; then A="-DCMAKE_CXX_COMPILER=clang++ -DCMAKE_C_COMPILER=clang"; L=linux-x64; else A="-DCMAKE_TOOLCHAIN_FILE=$NDK/build/cmake/android.toolchain.cmake -DANDROID_ABI=$t -DANDROID_PLATFORM=26 -DANDROID_STL=c++_static"; L=$t; fi
  cmake -S $H -B $OUT/$t -G Ninja -DCMAKE_BUILD_TYPE=Release -DCMAKE_CXX_FLAGS_RELEASE=-O3 -DPHYSX=$PHYSX -DBOX2D=$BOX2D -DHB=$HB $A > /dev/null; ninja -C $OUT/$t ${NINJA:-} | tail -${TAILN:-3}
  [ -f $OUT/$t/libstar3dphys.so ] && mkdir -p $H/lib/$L && cp $OUT/$t/libstar3dphys.so $H/lib/$L/ && ls -la $H/lib/$L || true
done
