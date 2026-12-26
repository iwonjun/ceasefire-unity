"""music.cpp가 만든 WAV를 게임에 넣을 OGG로 줄인다.
blender -b --factory-startup -P encode.py -- <WAV 폴더> <내보낼 폴더>"""
import aud, glob, os, sys
src, out = sys.argv[sys.argv.index('--') + 1:][:2]
for p in sorted(glob.glob(os.path.join(src, 'music_*.wav'))):
    to = os.path.join(out, os.path.basename(p)[:-4] + '.ogg'); aud.Sound.file(p).write(to, aud.RATE_44100, aud.CHANNELS_STEREO, aud.FORMAT_S16, aud.CONTAINER_OGG, aud.CODEC_VORBIS, 160000); print('OGG', os.path.basename(to), os.path.getsize(to) // 1024, 'KB')
