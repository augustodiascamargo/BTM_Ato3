import json
from pathlib import Path
import maya.standalone
maya.standalone.initialize(name='python')
import maya.cmds as cmds

source = r'C:\Users\56581064866\Downloads\sala das revoltas,1 revoluçao e corredores.mb'
cmds.file(source, open=True, force=True, prompt=False, executeScriptNodes=False)
meshes = cmds.ls(type='mesh', long=True, noIntermediate=True) or []
data = {'source': source, 'units': cmds.currentUnit(query=True, linear=True),
        'upAxis': cmds.upAxis(query=True, axis=True), 'meshCount': len(meshes),
        'references': cmds.file(query=True, reference=True) or [],
        'textures': [{'node': n, 'path': cmds.getAttr(n + '.fileTextureName')} for n in cmds.ls(type='file')],
        'roots': cmds.ls(assemblies=True, long=True), 'meshes': []}
for mesh in meshes:
    parent = cmds.listRelatives(mesh, parent=True, fullPath=True)[0]
    data['meshes'].append({'name': parent, 'bounds': cmds.exactWorldBoundingBox(parent),
                           'faces': cmds.polyEvaluate(mesh, face=True), 'visible': cmds.getAttr(parent + '.visibility')})
Path('Documentation/Act2/MayaMapInspection.json').write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding='utf-8')
print('MAP_INSPECTION_OK', data['units'], len(meshes))
maya.standalone.uninitialize()
