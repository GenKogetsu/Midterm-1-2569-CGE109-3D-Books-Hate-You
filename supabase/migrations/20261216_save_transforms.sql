begin;

create table game.save_transforms (
    id uuid primary key default gen_random_uuid(),
    save_uid varchar not null unique references game.saves(uid) on delete cascade,
    position_x double precision not null,
    position_y double precision not null,
    position_z double precision not null,
    rotation_y double precision not null
);

alter table game.save_transforms enable row level security;
grant select on game.save_transforms to bhy_api;
create policy api_access on game.save_transforms for select to bhy_api using (true);

create function game.sync_save_transform()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
    if new.position_x is null then
        delete from game.save_transforms where save_uid = new.uid;
    else
        insert into game.save_transforms (save_uid, position_x, position_y, position_z, rotation_y)
        values (new.uid, new.position_x, new.position_y, new.position_z, new.rotation_y)
        on conflict (save_uid) do update set
            position_x = excluded.position_x,
            position_y = excluded.position_y,
            position_z = excluded.position_z,
            rotation_y = excluded.rotation_y;
    end if;
    return new;
end;
$$;

revoke all on function game.sync_save_transform() from public;

create trigger saves_sync_transform
after insert or update of position_x, position_y, position_z, rotation_y on game.saves
for each row execute function game.sync_save_transform();

insert into game.save_transforms (save_uid, position_x, position_y, position_z, rotation_y)
select uid, position_x, position_y, position_z, rotation_y
from game.saves
where position_x is not null;

commit;
