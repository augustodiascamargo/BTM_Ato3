import json, os, sys
from pathlib import Path
import maya.standalone
maya.standalone.initialize(name='python')
import maya.cmds as cmds
import maya.mel as mel

cmds.file(r'C:\Users\56581064866\Downloads\sala das revoltas,1 revoluçao e corredores.mb', open=True, force=True, prompt=False, executeScriptNodes=False)
meshes = cmds.ls(type='mesh', long=True, allPaths=True, noIntermediate=True) or []
roots = sorted(set('|' + mesh.split('|')[1] for mesh in meshes))
missing = sorted(set(cmds.getAttr(n + '.fileTextureName') for n in cmds.ls(type='file') if cmds.getAttr(n + '.fileTextureName') and not os.path.isfile(cmds.getAttr(n + '.fileTextureName'))))
Path('Documentation/Act2/MissingMapTextures.json').write_text(json.dumps(missing, ensure_ascii=False, indent=2), encoding='utf-8')
cmds.loadPlugin('fbxmaya', quiet=True)
mel.eval('FBXResetExport;')
mel.eval('FBXExportTriangulate -v true;')
mel.eval('FBXExportSmoothingGroups -v true; FBXExportInputConnections -v false; FBXExportCameras -v false; FBXExportLights -v false; FBXExportBakeComplexAnimation -v false; FBXExportEmbeddedTextures -v false;')
output = Path('Assets/BTMAct2/Areas/Area01_CorredoresBiblioteca/Models/Act2_Museum_Source.fbx').resolve()
output.parent.mkdir(parents=True, exist_ok=True)
cmds.select(roots, replace=True)
mel.eval('FBXExport -f "' + output.as_posix() + '" -s;')
Path('Documentation/Act2/MapExport.json').write_text(json.dumps({'meshPaths': len(meshes), 'roots': len(roots), 'sourceUnits': cmds.currentUnit(q=True, linear=True), 'fbx': str(output), 'bytes': output.stat().st_size}, indent=2), encoding='utf-8')
print('MAP_EXPORT_OK', output.stat().st_size, flush=True)
# Maya 2027/USD crashes on interpreter teardown on this installation; files are already closed.
sys.stdout.flush()
os._exit(0)
