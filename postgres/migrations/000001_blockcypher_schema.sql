create table blockchain_snapshot (
    id bigint not null generated always as identity primary key,
    type varchar(64) not null,
    chain_id varchar(64) not null,
    created_at timestamptz not null,
    block_height bigint not null,
    block_hash varchar(128) not null,
    data jsonb not null
);

create index ix_created_at on blockchain_snapshot (type, chain_id, created_at desc);
create index ix_block_hash on blockchain_snapshot (type, chain_id, block_hash, created_at desc);
create index ix_block_height on blockchain_snapshot (type, chain_id, block_height, created_at desc);
