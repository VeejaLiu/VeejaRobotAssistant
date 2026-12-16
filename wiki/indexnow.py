"""Submit changed Wiki URLs only after the matching Pages deployment is visible."""
import hashlib
import json
import os
from pathlib import Path
import re
import sys
import time
from urllib.parse import urlsplit
from urllib.request import Request, urlopen
from xml.etree import ElementTree

ROOT = 'https://veejaliu.github.io/VeejaTerrariaMods/'


def entries(xml):
    pages = {}
    for entry in ElementTree.fromstring(xml).findall('{*}url'):
        url = entry.findtext('{*}loc')
        if not url or not url.startswith(ROOT) or '..' in urlsplit(url).path.split('/'):
            raise ValueError(f'Outside the Wiki: {url}')
        pages[url] = entry.findtext('{*}lastmod')
    if not pages:
        raise ValueError('Empty sitemap')
    return pages


def changed_urls(current, before):
    if os.getenv('GITHUB_EVENT_NAME') == 'workflow_dispatch':
        return sorted(current)
    changed = current.keys() ^ before.keys()
    changed.update(url for url in current if current[url] != before.get(url))
    return sorted(changed)


def fetch(name):
    with urlopen(ROOT + name, timeout=12) as response:
        return response.read()


def prepare(site, target):
    key, = [p for p in site.glob('*.txt') if re.fullmatch('[a-f0-9]{32}', p.stem)]
    if key.read_text().strip() != key.stem:
        raise ValueError('Invalid local IndexNow key file')
    sitemap = (site / 'sitemap.xml').read_bytes()
    current = entries(sitemap)
    try:
        before = entries(fetch('sitemap.xml?before=' + os.environ['GITHUB_RUN_ID']))
    except (OSError, ValueError, ElementTree.ParseError) as error:
        print(f'::warning::No usable previous sitemap, submitting current pages: {error}')
        before = {}
    target.mkdir(exist_ok=True)
    manifest = dict(urls=changed_urls(current, before), key=key.stem,
                    sha256=hashlib.sha256(sitemap).hexdigest())
    (target / 'changes.json').write_text(json.dumps(manifest))


def verify(manifest):
    revision = os.environ['GITHUB_SHA']
    for attempt in range(30):
        suffix = f'?verify={revision}-{attempt}'
        try:
            if fetch('revision.txt' + suffix).decode().strip() != revision:
                raise ValueError('Waiting for the published commit')
            if hashlib.sha256(fetch('sitemap.xml' + suffix)).hexdigest() != manifest['sha256']:
                raise ValueError('Waiting for matching sitemap')
            if fetch(manifest['key'] + '.txt').strip() != manifest['key'].encode():
                raise ValueError('IndexNow key does not match')
            print('Verified live Wiki at ' + revision)
            return
        except (OSError, ValueError) as error:
            print(f'Attempt {attempt + 1}: {error}', flush=True)
            time.sleep(10)
    raise RuntimeError('Could not verify the new Wiki deployment')


def notify(target):
    manifest = json.loads((target / 'changes.json').read_text())
    verify(manifest)
    urls, key = manifest['urls'], manifest['key']
    if not urls:
        print('No changed pages')
        return
    location = ROOT + key + '.txt'
    data = dict(host=urlsplit(ROOT).hostname, key=key, keyLocation=location, urlList=urls)
    request = Request('https://api.indexnow.org/indexnow', data=json.dumps(data).encode(),
                      headers={'Content-Type': 'application/json'})
    with urlopen(request, timeout=45) as response:
        if response.status not in (200, 202):
            raise RuntimeError(f'Unexpected status {response.status}')
        result = f'IndexNow HTTP {response.status} for {len(urls)} URLs'
        print(result)
        with open(os.environ['GITHUB_OUTPUT'], 'a') as output:
            print(f'status={response.status}', file=output)
        with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as summary:
            print(result, file=summary)


if __name__ == '__main__':
    if sys.argv[1] == 'prepare':
        prepare(Path(sys.argv[2]), Path(sys.argv[3]))
    elif sys.argv[1] == 'submit':
        notify(Path(sys.argv[2]))
    else:
        raise SystemExit('Expected prepare SITE MANIFEST or submit MANIFEST')
