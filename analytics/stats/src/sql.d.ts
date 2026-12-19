// The queries are bundled as text (see the [[rules]] in ../wrangler.toml)
declare module '*.sql' {
  const sql: string;
  export default sql;
}
