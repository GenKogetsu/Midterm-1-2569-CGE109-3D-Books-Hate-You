begin;

update game.levels
set scene_name = case level_id
    when 1 then 'LibraryRoom'
    when 3 then 'LibraryMaze'
end
where level_id in (1, 3)
  and scene_name in ('Floor1', 'Floor2');

commit;
