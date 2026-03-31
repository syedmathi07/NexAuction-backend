select *from "users"
select *from "roles"
select *from "usersRoles"
select *from "refreshTokens"
select *from "products"
select *from "outboxEvents"
select * from "auctions"
select * from "bids"

DELETE FROM "auctions" WHERE "AuctionId"='342ad03a-8508-44ec-99d4-04b886e7d1f4'
DELETE FROM "outboxEvents" WHERE "OutboxEventsId"='866f929f-0e9d-4887-b624-f7a27529e8a5'

select * from "refreshTokens" where "UID"='019c6a42-59ba-7a48-9f1a-7dcbd37d5d38'
select * from "refreshTokens" where "UID"='019c6a45-b9c5-7435-9ff1-d8f0ad0dce32'
DELETE FROM "roles" 
WHERE "Name" = 'Admin'

update "refreshTokens"
set "IsRevokes" = false where "Id" 

DELETE FROM "roles" 
WHERE "RId" = '019c6a10-f8de-7416-8e3c-ef666c5a0426'

DELETE FROM "refreshTokens"
WHERE "Id" = 7

CREATE OR REPLACE FUNCTION trigger_insert_outbox()
RETURNS TRIGGER AS $$
BEGIN
    -- Jab status 'closed' par update ho
    IF (NEW."Status" = 'closed' AND OLD."Status" != 'closed') THEN
        
        INSERT INTO "outboxEvents" (
            "OutboxEventsId", -- C# se aayi hui ID
            "EventType",      -- Fixed: Auction_Closed
            "Payload",        -- Auction ID
            "IsProcessed",    -- Aapki requirement: true
            "CreatedAt"       -- datetime now
        )
        VALUES (
            NEW."LastEventId", -- C# ne jo ID pass ki
            'Auction_Closed', 
            NEW."AuctionId"::text, 
            true,              -- Trigger se processed true kar rahe hain
            NOW()
        );
        
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_AuctionClosedSignal
AFTER UPDATE ON "auctions"
FOR EACH ROW
EXECUTE FUNCTION trigger_insert_outbox();



INSERT INTO "categories" ("CategoryId", "Name") VALUES 
(1, 'beauty'),
(2, 'fragrances'),
(3, 'furniture'),
(4, 'groceries');