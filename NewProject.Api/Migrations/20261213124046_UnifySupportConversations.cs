using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NewProject.Api.Migrations
{
    /// <inheritdoc />
    public partial class UnifySupportConversations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SupportConversations_CustomerId",
                table: "SupportConversations");

            migrationBuilder.AlterColumn<int>(
                name: "CustomerId",
                table: "SupportConversations",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "GuestEmail",
                table: "SupportConversations",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GuestName",
                table: "SupportConversations",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportConversations_CustomerId",
                table: "SupportConversations",
                column: "CustomerId",
                unique: true,
                filter: "[CustomerId] IS NOT NULL");

            migrationBuilder.Sql("""
                ;WITH LegacyCustomers AS
                (
                    SELECT
                        sm.UserId,
                        MIN(sm.CreatedAtUtc) AS CreatedAtUtc,
                        MAX(COALESCE(sm.RepliedAtUtc, sm.CreatedAtUtc)) AS UpdatedAtUtc
                    FROM dbo.SupportMessages AS sm
                    INNER JOIN dbo.Users AS u ON u.Id = sm.UserId
                    WHERE sm.UserId IS NOT NULL AND u.Role = N'Customer'
                    GROUP BY sm.UserId
                )
                INSERT INTO dbo.SupportConversations
                    (CustomerId, Subject, Status, CreatedAtUtc, UpdatedAtUtc)
                SELECT
                    lc.UserId,
                    COALESCE(firstMessage.Subject, N'NOYA Support'),
                    COALESCE(lastMessage.Status, N'New'),
                    lc.CreatedAtUtc,
                    lc.UpdatedAtUtc
                FROM LegacyCustomers AS lc
                OUTER APPLY
                (
                    SELECT TOP (1) sm.Subject
                    FROM dbo.SupportMessages AS sm
                    WHERE sm.UserId = lc.UserId
                    ORDER BY sm.CreatedAtUtc, sm.Id
                ) AS firstMessage
                OUTER APPLY
                (
                    SELECT TOP (1) sm.Status
                    FROM dbo.SupportMessages AS sm
                    WHERE sm.UserId = lc.UserId
                    ORDER BY COALESCE(sm.RepliedAtUtc, sm.CreatedAtUtc) DESC, sm.Id DESC
                ) AS lastMessage
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM dbo.SupportConversations AS existing
                    WHERE existing.CustomerId = lc.UserId
                );

                DECLARE @GuestConversationMap TABLE
                (
                    LegacySupportMessageId int NOT NULL,
                    ConversationId int NOT NULL
                );

                MERGE dbo.SupportConversations AS target
                USING
                (
                    SELECT
                        sm.Id AS LegacySupportMessageId,
                        sm.Name,
                        sm.Email,
                        sm.Subject,
                        sm.Status,
                        sm.CreatedAtUtc,
                        COALESCE(sm.RepliedAtUtc, sm.CreatedAtUtc) AS UpdatedAtUtc
                    FROM dbo.SupportMessages AS sm
                    LEFT JOIN dbo.Users AS u ON u.Id = sm.UserId
                    WHERE u.Id IS NULL OR u.Role <> N'Customer'
                ) AS source
                ON 1 = 0
                WHEN NOT MATCHED THEN
                    INSERT (CustomerId, GuestName, GuestEmail, Subject, Status, CreatedAtUtc, UpdatedAtUtc)
                    VALUES (NULL, source.Name, source.Email, source.Subject, source.Status,
                            source.CreatedAtUtc, source.UpdatedAtUtc)
                OUTPUT source.LegacySupportMessageId, inserted.Id
                    INTO @GuestConversationMap (LegacySupportMessageId, ConversationId);

                INSERT INTO dbo.SupportChatMessages
                    (ConversationId, SenderUserId, SenderRole, Content, SentAtUtc,
                     IsReadByAdmin, IsReadByCustomer)
                SELECT
                    COALESCE(customerConversation.Id, guestConversation.ConversationId),
                    CASE WHEN customerConversation.Id IS NOT NULL THEN sm.UserId ELSE NULL END,
                    N'Customer', sm.Message, sm.CreatedAtUtc, 0, 1
                FROM dbo.SupportMessages AS sm
                LEFT JOIN dbo.Users AS u ON u.Id = sm.UserId
                LEFT JOIN dbo.SupportConversations AS customerConversation
                    ON customerConversation.CustomerId = sm.UserId AND u.Role = N'Customer'
                LEFT JOIN @GuestConversationMap AS guestConversation
                    ON guestConversation.LegacySupportMessageId = sm.Id
                WHERE customerConversation.Id IS NOT NULL
                   OR guestConversation.ConversationId IS NOT NULL;

                INSERT INTO dbo.SupportChatMessages
                    (ConversationId, SenderUserId, SenderRole, Content, SentAtUtc,
                     IsReadByAdmin, IsReadByCustomer)
                SELECT
                    COALESCE(customerConversation.Id, guestConversation.ConversationId),
                    NULL,
                    N'Admin', sm.AdminReply, COALESCE(sm.RepliedAtUtc, sm.CreatedAtUtc), 1, 0
                FROM dbo.SupportMessages AS sm
                LEFT JOIN dbo.Users AS u ON u.Id = sm.UserId
                LEFT JOIN dbo.SupportConversations AS customerConversation
                    ON customerConversation.CustomerId = sm.UserId AND u.Role = N'Customer'
                LEFT JOIN @GuestConversationMap AS guestConversation
                    ON guestConversation.LegacySupportMessageId = sm.Id
                WHERE NULLIF(LTRIM(RTRIM(sm.AdminReply)), N'') IS NOT NULL
                  AND (customerConversation.Id IS NOT NULL
                       OR guestConversation.ConversationId IS NOT NULL);

                ;WITH LatestLegacyActivity AS
                (
                    SELECT
                        conversation.Id AS ConversationId,
                        sm.Status,
                        COALESCE(sm.RepliedAtUtc, sm.CreatedAtUtc) AS UpdatedAtUtc,
                        ROW_NUMBER() OVER
                        (
                            PARTITION BY conversation.Id
                            ORDER BY COALESCE(sm.RepliedAtUtc, sm.CreatedAtUtc) DESC, sm.Id DESC
                        ) AS RowNumber
                    FROM dbo.SupportMessages AS sm
                    LEFT JOIN dbo.Users AS u ON u.Id = sm.UserId
                    INNER JOIN dbo.SupportConversations AS conversation
                        ON conversation.CustomerId = sm.UserId AND u.Role = N'Customer'
                )
                UPDATE conversation
                SET Status = latest.Status,
                    UpdatedAtUtc = latest.UpdatedAtUtc
                FROM dbo.SupportConversations AS conversation
                INNER JOIN LatestLegacyActivity AS latest
                    ON latest.ConversationId = conversation.Id
                WHERE latest.RowNumber = 1
                  AND conversation.UpdatedAtUtc <= latest.UpdatedAtUtc;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM dbo.SupportConversations WHERE CustomerId IS NULL)
                    THROW 51000, 'Cannot roll back unified support while guest conversations exist.', 1;
                """);

            migrationBuilder.DropIndex(
                name: "IX_SupportConversations_CustomerId",
                table: "SupportConversations");

            migrationBuilder.DropColumn(
                name: "GuestEmail",
                table: "SupportConversations");

            migrationBuilder.DropColumn(
                name: "GuestName",
                table: "SupportConversations");

            migrationBuilder.AlterColumn<int>(
                name: "CustomerId",
                table: "SupportConversations",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupportConversations_CustomerId",
                table: "SupportConversations",
                column: "CustomerId",
                unique: true);
        }
    }
}
