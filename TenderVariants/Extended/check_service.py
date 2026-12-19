"""Verify that service stations can detect and fill exported tenders.

PitStop only accepts a collider tagged MainTriggerCollider. The stock tender has
that tag on its collision box; CCL's ServiceCollider applies it at spawn.
"""

import argparse
from pathlib import Path

import UnityPy

from check_shovel import find_transform, proxies
from prepare import component

RECEIVERS = {'/Water target': 20, '/Coal target': 21}


def check_bundle(bundle, vehicle_id):
    env = UnityPy.load(str(bundle))
    owners = [o.read(check_read=False).m_GameObject.path_id for o in env.objects
              if o.type.name == 'MonoBehaviour'
              and o.read(check_read=False).m_Script.read().m_ClassName == 'ServiceCollider']
    assert len(owners) == 1, f'{vehicle_id}: expected one ServiceCollider, found {len(owners)}'
    box, _ = find_transform(bundle, vehicle_id + '_template', '/[colliders]/[collision]/collision')
    assert box.m_GameObject.path_id == owners[0], f'{vehicle_id}: ServiceCollider is not on the collision box'
    collider = component(box, 'BoxCollider').read()
    assert collider.m_Enabled and not collider.m_IsTrigger and box.m_GameObject.read().m_IsActive
    for path, resource in RECEIVERS.items():
        target, _ = find_transform(bundle, vehicle_id + '_interactables', path)
        scripts = proxies(target.m_GameObject.read())
        assert int(scripts['LocoResourceReceiverProxy'].resourceType) == resource, f'{vehicle_id}: {path}'
        assert component(target, 'BoxCollider').read().m_IsTrigger
    print(f'{vehicle_id}: service collider and water/coal receivers verified')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('long_bundle', type=Path)
    parser.add_argument('short_bundle', type=Path)
    args = parser.parse_args()
    check_bundle(args.long_bundle, 'RearrangedS282_ExtendedTender')
    check_bundle(args.short_bundle, 'RearrangedS282_ShortenedTender')


if __name__ == '__main__':
    main()
