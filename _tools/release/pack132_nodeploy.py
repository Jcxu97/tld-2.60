# V13.2 sb pack while the game is running: build with -p:NoDeploy=true, skip the game deploy and the ModComponent
# Misery patch (both write into the game's locked Mods folder). Deploy into the game later, after it is closed.
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import release as R


def build(k):
    R.run(['dotnet', 'build', os.path.join(R.REPO, R.PKGS[k]['csproj']), '-c', 'Release', '-nologo', '-v', 'q', '-p:NoDeploy=true'])
    return os.path.join(R.REPO, R.PKGS[k]['out'])


R.build = build
R.game_running = lambda: False
R.deploy = lambda *a, **k: None
R.patch_modcomponent = lambda: None
R.pack(['sb'])
