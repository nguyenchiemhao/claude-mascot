import { createServer } from 'http';
import { readFile } from 'fs';
import { extname, join, resolve, sep } from 'path';
import { fileURLToPath } from 'url';

const HOST = '127.0.0.1';
const PORT = 5173;
const ROOT = resolve(fileURLToPath(new URL('..', import.meta.url)));
const TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
};

// Finds the file for a request
// Input: url (string from the request)
// Output: absolute path, or null when it is not a page file
const findFile = (url) => {
  const { pathname } = new URL(url, `http://${HOST}`);
  const path = resolve(join(ROOT, decodeURIComponent(pathname)));

  if (path === ROOT) return join(ROOT, 'index.html');
  if (!path.startsWith(ROOT + sep) || !TYPES[extname(path)]) return null;
  return path;
};

// Answers one request
// Input: request, response
// Output: none
const handle = (request, response) => {
  let path = null;

  try {
    path = findFile(request.url);
  } catch (error) {
    console.error(`Bad request ${request.url}: ${error.message}`);
  }
  if (!path) {
    response.writeHead(404).end();
    return;
  }
  readFile(path, (error, content) => {
    if (error) {
      response.writeHead(404).end();
      return;
    }
    response.writeHead(200, {
      'Content-Type': TYPES[extname(path)],
      'Cache-Control': 'no-store',
    });
    response.end(content);
  });
};

createServer(handle).listen(PORT, HOST, () =>
  console.log(`Fish Desk: http://${HOST}:${PORT}/`)
);
