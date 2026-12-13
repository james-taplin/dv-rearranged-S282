"""Verify exported tender shovel triggers against the stock external interactables."""

import argparse
from pathlib import Path

import numpy as np
import UnityPy

from prepare import component, matrix, parts, xyz


def find_transform(asset_path, prefab_name, child_path):
    env = UnityPy.load(str(asset_path))
    prefab = next(obj.read() for obj in env.objects
                  if obj.type.name == 'GameObject' and obj.read().m_Name == prefab_name)
    root = next(entry.component.read() for entry in prefab.m_Component
                if entry.component.deref().type.name == 'Transform')
    return next((transform, pose) for path, transform, pose in
                parts(root, np.linalg.inv(matrix(root))) if path == child_path)


def proxies(game_object):
    result = {}
    for entry in game_object.m_Component:
        obj = entry.component.deref()
        if obj.type.name == 'MonoBehaviour':
            data = obj.read_typetree(wrap=True)
            result[data.m_Script.read().m_ClassName] = data
    return result


def check_bundle(bundle, vehicle_id, stock_transform, stock_pose):
    try:
        transform, pose = find_transform(bundle, vehicle_id + '_interactables', '/coal pile trigger')
    except StopIteration:
        # The 1.0.5 export used this name for the shovel collider.
        transform, pose = find_transform(bundle, vehicle_id + '_interactables', '/Shovel coal pile')
    collider_entry = component(transform, 'BoxCollider')
    collider = collider_entry.read()
    stock_collider = component(stock_transform, 'BoxCollider').read()
    assert collider.m_IsTrigger and collider.m_Enabled, f'{vehicle_id}: shovel collider must be an enabled trigger'
    np.testing.assert_allclose(pose, stock_pose, atol=1e-6)
    np.testing.assert_allclose(xyz(collider.m_Center), xyz(stock_collider.m_Center), atol=1e-6)
    np.testing.assert_allclose(xyz(collider.m_Size), xyz(stock_collider.m_Size), atol=1e-6)

    game_object = transform.m_GameObject.read()
    stock_layer = stock_transform.m_GameObject.read().m_Layer
    assert game_object.m_Layer == stock_layer, f'{vehicle_id}: shovel collider changed layer'
    scripts = proxies(game_object)
    assert scripts['InteriorNonStandardLayerProxy'].Layer == stock_layer
    assert not scripts['ShovelCoalPileProxy'].isInfinite
    targets = scripts['ItemUseTargetProxy'].targetColliders
    assert len(targets) == 2, f'{vehicle_id}: expected physical and desktop shovel targets'
    assert game_object.m_IsActive and stock_layer == 12
    child_name = 'coal pile trigger interactablelayer'
    def desktop_child(parent):
        return next(c.read() for c in parent.m_Children if c.read().m_GameObject.read().m_Name == child_name)

    desktop = desktop_child(transform)
    stock_desktop = desktop_child(stock_transform)
    desktop_go = desktop.m_GameObject.read()
    assert desktop_go.m_IsActive and desktop_go.m_Layer == stock_desktop.m_GameObject.read().m_Layer == 22
    assert proxies(desktop_go)['InteriorNonStandardLayerProxy'].Layer == 22
    np.testing.assert_allclose(matrix(desktop), matrix(stock_desktop), atol=1e-6)
    desktop_entry = component(desktop, 'BoxCollider')
    box = desktop_entry.read()
    stock_box = component(stock_desktop, 'BoxCollider').read()
    assert box.m_IsTrigger and box.m_Enabled
    np.testing.assert_allclose(xyz(box.m_Center), xyz(stock_box.m_Center), atol=1e-6)
    np.testing.assert_allclose(xyz(box.m_Size), xyz(stock_box.m_Size), atol=1e-6)
    assert {t.deref().path_id for t in targets} == {collider_entry.path_id, desktop_entry.path_id}
    center = pose @ np.r_[xyz(collider.m_Center), 1]
    print(f'{vehicle_id}: physical and desktop shovel targets verified, center {center[:3].round(5).tolist()} m')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('resources', type=Path)
    parser.add_argument('long_bundle', type=Path)
    parser.add_argument('short_bundle', type=Path)
    args = parser.parse_args()
    stock_transform, stock_pose = find_transform(
        args.resources, 'LocoS282B_ExternalInteractables', '/Coal&Water/coal pile trigger')
    check_bundle(args.long_bundle, 'RearrangedS282_ExtendedTender', stock_transform, stock_pose)
    check_bundle(args.short_bundle, 'RearrangedS282_ShortenedTender', stock_transform, stock_pose)


if __name__ == '__main__':
    main()
