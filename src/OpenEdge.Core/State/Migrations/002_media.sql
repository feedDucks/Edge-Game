CREATE TABLE source (
  id TEXT PRIMARY KEY, name TEXT NOT NULL, root TEXT NOT NULL,
  enabled INTEGER NOT NULL DEFAULT 1, images INTEGER NOT NULL DEFAULT 1,
  videos INTEGER NOT NULL DEFAULT 1, sort_order INTEGER NOT NULL DEFAULT 0
);
CREATE TABLE folder_rule (
  source_id TEXT NOT NULL REFERENCES source(id) ON DELETE CASCADE,
  rel_path TEXT NOT NULL, included INTEGER NOT NULL,
  PRIMARY KEY (source_id, rel_path)
);
CREATE TABLE media (
  id TEXT PRIMARY KEY,
  source_id TEXT NOT NULL REFERENCES source(id) ON DELETE CASCADE,
  rel_path TEXT NOT NULL, dir TEXT NOT NULL, file_name TEXT NOT NULL,
  kind INTEGER NOT NULL,                  -- 0 image, 1 video, 2 gif
  size INTEGER NOT NULL, mtime INTEGER NOT NULL,
  quick_fp TEXT,                          -- NULL = not computed, '' = unreadable
  width INTEGER, height INTEGER,          -- 0 = probe failed
  duration_ms INTEGER,
  missing INTEGER NOT NULL DEFAULT 0, added_at TEXT NOT NULL,
  UNIQUE (source_id, rel_path)
);
CREATE INDEX ix_media_size ON media(size);
CREATE INDEX ix_media_dir ON media(source_id, dir);
CREATE TABLE media_alias (
  media_id TEXT NOT NULL REFERENCES media(id) ON DELETE CASCADE,
  source_id TEXT NOT NULL, rel_path TEXT NOT NULL,
  PRIMARY KEY (media_id, source_id, rel_path)
);
CREATE TABLE tag (
  id INTEGER PRIMARY KEY AUTOINCREMENT,
  name TEXT NOT NULL UNIQUE COLLATE NOCASE,
  category TEXT NOT NULL DEFAULT 'Custom',
  exclusive_group INTEGER, sort_order INTEGER NOT NULL DEFAULT 0,
  builtin INTEGER NOT NULL DEFAULT 0, hint TEXT
);
CREATE TABLE media_tag (
  media_id TEXT NOT NULL REFERENCES media(id) ON DELETE CASCADE,
  tag_id INTEGER NOT NULL REFERENCES tag(id) ON DELETE CASCADE,
  PRIMARY KEY (media_id, tag_id)
);
CREATE INDEX ix_media_tag_tag ON media_tag(tag_id, media_id);