"""Notify IndexNow about changes to the published GitHub Pages project."""
import json
import os
from pathlib import Path
import re
import subprocess
import sys
from urllib.parse import urlsplit
from urllib.request import Request, urlopen
from xml.etree import ElementTree

ROOT = 'https://veejaliu.github.io/VeejaTerrariaMods/'


def entries(xml):
    pages = {}
    for entry in ElementTree.fromstring(xml).findall('{*}url'):
        url = entry.findtext('{*}loc')
        if not url.startswith(ROOT) or '..' in urlsplit(url).path.split('/'):
            raise ValueError(f'Outside the Wiki: {url}')
        pages[url] = entry.findtext('{*}lastmod')
    return pages


def changed_urls(site, previous, key_file):
    current = entries((site / 'sitemap.xml').read_bytes())
    # The verification file marks the first deployment with IndexNow enabled.
    old_files = subprocess.check_output(
        ['git', 'ls-tree', '--name-only', previous], cwd=site, text=True
    ).splitlines()
    if key_file.name not in old_files or os.getenv('GITHUB_EVENT_NAME') == 'workflow_dispatch':
        return sorted(current)
    before = entries(subprocess.check_output(
        ['git', 'show', previous + ':sitemap.xml'], cwd=site
    ))
    changed = current.keys() ^ before.keys()
    changed.update(url for url in current if current[url] != before.get(url))
    return sorted(changed)


def notify(site, previous):
    key_file, = [path for path in site.glob('*.txt') if re.fullmatch('[a-f0-9]{32}', path.stem)]
    urls = changed_urls(site, previous, key_file)
    if not urls:
        print('No changed pages')
        return
    location = ROOT + key_file.name
    with urlopen(location, timeout=30) as response:
        if response.read().strip() != key_file.stem.encode():
            raise ValueError('Public IndexNow verification file does not match')
    data = dict(host=urlsplit(ROOT).hostname, key=key_file.stem, keyLocation=location, urlList=urls)
    request = Request('https://api.indexnow.org/indexnow', data=json.dumps(data).encode(),
                      headers={'Content-Type': 'application/json'})
    with urlopen(request, timeout=45) as response:
        if response.status not in (200, 202):
            raise RuntimeError(f'Unexpected status {response.status}')
        result = f'IndexNow HTTP {response.status} for {len(urls)} URLs'
        print(result)
        with open(os.environ["GITHUB_OUTPUT"], "a") as output:
            print(f"status={response.status}", file=output)
        with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as summary:
            print(result, file=summary)


if __name__ == '__main__':
    notify(Path(sys.argv[1]), sys.argv[2])
