-- 既存の m_window_number.wall_number / position_number から
-- 新仕様 t_window_placement に初期データを作成する任意スクリプトです。

INSERT INTO public.t_window_placement
(
    window_number_id,
    cell_row,
    cell_col,
    edge_type,
    position_index,
    delete_flag,
    insert_user,
    insert_date_time,
    update_user,
    update_date_time
)
SELECT
    w.id,
    CASE
        WHEN w.wall_number = 1 THEN 1
        WHEN w.wall_number = 3 THEN 5
        ELSE w.position_number
    END AS cell_row,
    CASE
        WHEN w.wall_number = 2 THEN 5
        WHEN w.wall_number = 4 THEN 1
        ELSE w.position_number
    END AS cell_col,
    CASE w.wall_number
        WHEN 1 THEN 1
        WHEN 2 THEN 2
        WHEN 3 THEN 3
        WHEN 4 THEN 4
        ELSE 1
    END AS edge_type,
    w.position_number AS position_index,
    false AS delete_flag,
    'migration' AS insert_user,
    CURRENT_TIMESTAMP AS insert_date_time,
    'migration' AS update_user,
    CURRENT_TIMESTAMP AS update_date_time
FROM public.m_window_number w
WHERE w.delete_flag = false
  AND NOT EXISTS
  (
      SELECT 1
      FROM public.t_window_placement p
      WHERE p.window_number_id = w.id
        AND p.delete_flag = false
  );

INSERT INTO public.t_window_placement_template
(
    window_number_template_id,
    cell_row,
    cell_col,
    edge_type,
    position_index,
    delete_flag,
    insert_user,
    insert_date_time,
    update_user,
    update_date_time
)
SELECT
    w.id,
    CASE
        WHEN w.wall_number = 1 THEN 1
        WHEN w.wall_number = 3 THEN 5
        ELSE w.position_number
    END AS cell_row,
    CASE
        WHEN w.wall_number = 2 THEN 5
        WHEN w.wall_number = 4 THEN 1
        ELSE w.position_number
    END AS cell_col,
    CASE w.wall_number
        WHEN 1 THEN 1
        WHEN 2 THEN 2
        WHEN 3 THEN 3
        WHEN 4 THEN 4
        ELSE 1
    END AS edge_type,
    w.position_number AS position_index,
    false AS delete_flag,
    'migration' AS insert_user,
    CURRENT_TIMESTAMP AS insert_date_time,
    'migration' AS update_user,
    CURRENT_TIMESTAMP AS update_date_time
FROM public.m_window_number_template w
WHERE w.delete_flag = false
  AND NOT EXISTS
  (
      SELECT 1
      FROM public.t_window_placement_template p
      WHERE p.window_number_template_id = w.id
        AND p.delete_flag = false
  );
