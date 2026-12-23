/**
 * The scratchpad's SQLite schema and its two finalize link queries, kept in a
 * plain module (no `cloudflare:workers` import) so they can be exercised
 * against a real SQLite engine in tests as well as inside the Durable Object.
 */
/**
 * `page_links` holds one row per crawled page — its internal link targets as
 * a JSON array of URL strings — instead of one row per edge. Rows written is
 * the DO SQLite billing unit, and link edges dominate an audit's writes.
 * WITHOUT ROWID keeps the TEXT primary key as the table itself, so a page
 * costs exactly one row written rather than a row plus an autoindex entry.
 *
 * The legacy per-edge `links` table is still declared (without its target
 * index, which nothing queries any more) so an audit that was mid-crawl when
 * the JSON layout shipped can still be finalized from the rows its earlier
 * chunks wrote. Delete the table and the UNION ALL branches in the queries
 * below after 2026-09-10: the 7-day cleanup alarm guarantees every such
 * object is finished or wiped by then.
 */
export declare const SCRATCHPAD_SCHEMA_SQL = "\n  CREATE TABLE IF NOT EXISTS frontier (\n    url TEXT PRIMARY KEY,\n    depth INTEGER,\n    source TEXT NOT NULL,\n    in_sitemap INTEGER NOT NULL DEFAULT 0,\n    state TEXT NOT NULL DEFAULT 'pending',\n    chunk_no INTEGER\n  );\n  CREATE INDEX IF NOT EXISTS frontier_claim_idx ON frontier (state, source);\n  CREATE TABLE IF NOT EXISTS page_links (\n    page_id TEXT PRIMARY KEY,\n    url TEXT NOT NULL,\n    targets_json TEXT NOT NULL\n  ) WITHOUT ROWID;\n  CREATE TABLE IF NOT EXISTS links (\n    source_page_id TEXT NOT NULL,\n    source_url TEXT NOT NULL,\n    target_url TEXT NOT NULL,\n    PRIMARY KEY (source_page_id, target_url)\n  );\n  CREATE TABLE IF NOT EXISTS page_mirror (\n    page_id TEXT PRIMARY KEY,\n    url TEXT NOT NULL UNIQUE,\n    status_code INTEGER,\n    fetch_class TEXT NOT NULL,\n    redirect_url TEXT\n  );\n  CREATE INDEX IF NOT EXISTS page_mirror_redirect_idx ON page_mirror (redirect_url);\n";
/**
 * The next pending URLs for one crawl chunk. Takes (pagesLeftAfterChunk,
 * limit), where pagesLeftAfterChunk is the audit's page budget once this
 * chunk's pages are crawled.
 *
 * Pages a link has reached go first, oldest first, because only a link gives
 * a page its click depth; pages only the sitemap lists follow. On a site
 * whose links keep leading to more unlisted pages (tag archives, filters),
 * that order alone spends the whole budget before the crawl gets back to the
 * sitemap. So a page the sitemap doesn't list is claimed only while the
 * budget left after this chunk still covers every sitemap page waiting.
 * Depth 0 is the start page, which is crawled either way.
 */
export declare const FRONTIER_CLAIM_SQL = "\n  SELECT url, depth, in_sitemap FROM frontier\n  WHERE state = 'pending' AND (\n    in_sitemap = 1 OR depth = 0 OR (\n      SELECT COUNT(*) FROM frontier WHERE state = 'pending' AND in_sitemap = 1\n    ) <= ?\n  )\n  ORDER BY CASE source WHEN 'link' THEN 0 ELSE 1 END, rowid\n  LIMIT ?\n";
/**
 * Queue one link-discovered URL. Already-seen URLs keep their row (the
 * global dedup), except that a pending row with no click depth yet — almost
 * always a sitemap seed — takes the link's depth and link-queue priority
 * while keeping its in-sitemap flag. Sitemap seeding covers the whole
 * sitemap, so without this every linked sitemap page would crawl in sitemap
 * order with no depth. Takes (url, depth).
 */
export declare const FRONTIER_DISCOVER_SQL = "\n  INSERT INTO frontier (url, depth, source, in_sitemap) VALUES (?, ?, 'link', 0)\n  ON CONFLICT(url) DO UPDATE SET source = 'link', depth = excluded.depth\n  WHERE frontier.state = 'pending' AND frontier.depth IS NULL\n    AND excluded.depth IS NOT NULL\n";
/**
 * Every internal link whose target we crawled and saw fail. `json_each`
 * expands a page's target array into one row per edge; the join is on
 * page_mirror's UNIQUE url, so it stays an index seek per link. CROSS JOIN
 * pins that order — left to itself the planner drives page_mirror off
 * `fetch_class` via an automatic index and re-expands the JSON array per
 * candidate, which is quadratic in page count. Takes the issue cap as its
 * only parameter.
 */
export declare const BROKEN_LINKS_SQL = "\n  SELECT source_page_id, source_url, target_url, target_status FROM (\n    SELECT p.page_id AS source_page_id, p.url AS source_url, j.value AS target_url,\n           m.status_code AS target_status\n    FROM page_links p, json_each(p.targets_json) AS j\n    CROSS JOIN page_mirror m ON m.url = j.value\n    WHERE m.status_code >= 400 AND m.fetch_class = 'ok'\n    UNION ALL\n    SELECT l.source_page_id, l.source_url, l.target_url, m.status_code AS target_status\n    FROM links l JOIN page_mirror m ON m.url = l.target_url\n    WHERE m.status_code >= 400 AND m.fetch_class = 'ok'\n  )\n  ORDER BY source_page_id, target_url\n  LIMIT ?\n";
/**
 * Pages nothing links to. The inbound set is built once and anti-joined,
 * rather than probed per page: without the old per-edge target index a
 * correlated NOT EXISTS would rescan the whole edge set for every page.
 * Self-links don't count (a page linking to itself doesn't rescue it), and
 * page_id is 1:1 with url in page_mirror, so comparing URLs is the same test
 * the per-edge form made on ids. Takes the start URL as its only parameter.
 */
export declare const ORPHAN_PAGES_SQL = "\n  SELECT m.page_id, m.url FROM page_mirror m\n  LEFT JOIN (\n    SELECT DISTINCT j.value AS target_url\n    FROM page_links p, json_each(p.targets_json) AS j\n    WHERE j.value != p.url\n    UNION ALL\n    SELECT DISTINCT l.target_url\n    FROM links l\n    WHERE l.target_url != l.source_url\n  ) inbound ON inbound.target_url = m.url\n  WHERE m.url != ?\n    AND m.fetch_class = 'ok'\n    AND m.status_code >= 200 AND m.status_code < 300\n    AND inbound.target_url IS NULL\n    AND NOT EXISTS (\n      SELECT 1 FROM page_mirror r WHERE r.redirect_url = m.url\n    )\n";
