/**
 * The API is called on the same origin (`/api/...`):
 * - `ng serve` forwards `/api` to http://localhost:5094 (proxy.conf.json);
 * - in Docker, nginx forwards `/api` to the `api` service.
 * Set an absolute URL here only if the API is hosted on another domain (then CORS applies).
 */
export const environment = {
  apiUrl: '',
};
