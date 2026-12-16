"""Offline deployment checks. Run with python3 -m unittest discover -s wiki."""
import json
import os
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

import indexnow as ix


class IndexNowTest(unittest.TestCase):
    @patch.dict(os.environ, GITHUB_EVENT_NAME='push')
    def test_incremental(self):
        old = {'deleted': '1', 'same': '2', 'changed': '3'}
        new = {'new': '4', 'same': '2', 'changed': '5'}
        self.assertEqual(ix.changed_urls(new, old), ['changed', 'deleted', 'new'])
        self.assertFalse(ix.changed_urls(old, old))
        with patch.dict(os.environ, GITHUB_EVENT_NAME='workflow_dispatch'):
            self.assertEqual(ix.changed_urls(new, old), sorted(new))

    def test_scope(self):
        for url in ('https://example.org/', ix.ROOT + '../private'):
            with self.assertRaises(ValueError):
                ix.entries(f'<urlset><url><loc>{url}</loc></url></urlset>')

    @patch.dict(os.environ, GITHUB_EVENT_NAME='push', GITHUB_RUN_ID='1', GITHUB_SHA='new')
    def test_deploy(self):
        with TemporaryDirectory() as tmp:
            site = Path(tmp)
            key = 'a' * 32
            (site / (key + '.txt')).write_text(key)
            data = f'<urlset><url><loc>{ix.ROOT}</loc></url></urlset>'.encode()
            (site / 'sitemap.xml').write_bytes(data)
            with patch.object(ix, 'fetch', return_value=data):
                ix.prepare(site, site)
            manifest = json.loads((site / 'changes.json').read_text())
            self.assertEqual(manifest['urls'], [])
            with patch.object(ix, 'fetch', side_effect=[b'old', b'new', b'old map', b'new', data, key.encode()]), \
                 patch.object(ix.time, 'sleep') as sleep, patch.object(ix, 'urlopen') as post:
                ix.notify(site)
                self.assertEqual(sleep.call_count, 2)
                post.assert_not_called()
