using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlazorApp17.Migrations.XDb
{
    /// <inheritdoc />
    public partial class InitialGiving17 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Giving");

            migrationBuilder.CreateTable(
                name: "Campaign",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Target = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campaign", x => x.Id);
                    table.CheckConstraint("CK_Campaign_Dates", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_Campaign_Target", "[Target] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Donor",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Donor", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VolunteerTeam",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VolunteerTeam", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Donation",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonorId = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    PaymentMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Donation", x => x.Id);
                    table.CheckConstraint("CK_Donation_Status", "[Status] IN (0,1,2)");
                    table.CheckConstraint("CK_Donation_Value", "([Kind] = 0 AND [Amount] > 0 AND [Quantity] = 0) OR ([Kind] = 1 AND [Amount] = 0 AND [Quantity] > 0 AND LEN([Unit]) > 0 AND [Unit] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Donation_Campaign_CampaignId",
                        column: x => x.CampaignId,
                        principalSchema: "Giving",
                        principalTable: "Campaign",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Donation_Donor_DonorId",
                        column: x => x.DonorId,
                        principalSchema: "Giving",
                        principalTable: "Donor",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Volunteer",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Gender = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)0),
                    VolunteerTeamId = table.Column<int>(type: "int", nullable: false),
                    ImagePath = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedDateTime = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Volunteer", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Volunteer_VolunteerTeam",
                        column: x => x.VolunteerTeamId,
                        principalSchema: "Giving",
                        principalTable: "VolunteerTeam",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Receipt",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonationId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IssuedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Receipt", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Receipt_Donation_DonationId",
                        column: x => x.DonationId,
                        principalSchema: "Giving",
                        principalTable: "Donation",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Assignment",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VolunteerId = table.Column<int>(type: "int", nullable: false),
                    CampaignId = table.Column<int>(type: "int", nullable: false),
                    Duty = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DutyDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assignment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Assignment_Campaign_CampaignId",
                        column: x => x.CampaignId,
                        principalSchema: "Giving",
                        principalTable: "Campaign",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Assignment_Volunteer_VolunteerId",
                        column: x => x.VolunteerId,
                        principalSchema: "Giving",
                        principalTable: "Volunteer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VolunteerProfile",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VolunteerId = table.Column<int>(type: "int", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Skill = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DecisionNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VolunteerProfile", x => x.Id);
                    table.CheckConstraint("CK_Profile_Status", "[Status] BETWEEN 0 AND 7");
                    table.ForeignKey(
                        name: "FK_VolunteerProfile_Volunteer_VolunteerId",
                        column: x => x.VolunteerId,
                        principalSchema: "Giving",
                        principalTable: "Volunteer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Participation",
                schema: "Giving",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssignmentId = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<DateTime>(type: "date", nullable: false),
                    Hours = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Participation", x => x.Id);
                    table.CheckConstraint("CK_Participation_Hours", "[Hours] > 0 AND [Hours] <= 24");
                    table.ForeignKey(
                        name: "FK_Participation_Assignment_AssignmentId",
                        column: x => x.AssignmentId,
                        principalSchema: "Giving",
                        principalTable: "Assignment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Assignment_CampaignId",
                schema: "Giving",
                table: "Assignment",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_Assignment_VolunteerId_CampaignId_DutyDate",
                schema: "Giving",
                table: "Assignment",
                columns: new[] { "VolunteerId", "CampaignId", "DutyDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Donation_CampaignId",
                schema: "Giving",
                table: "Donation",
                column: "CampaignId");

            migrationBuilder.CreateIndex(
                name: "IX_Donation_DonorId",
                schema: "Giving",
                table: "Donation",
                column: "DonorId");

            migrationBuilder.CreateIndex(
                name: "IX_Donor_Email",
                schema: "Giving",
                table: "Donor",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Participation_AssignmentId_Day",
                schema: "Giving",
                table: "Participation",
                columns: new[] { "AssignmentId", "Day" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Receipt_DonationId",
                schema: "Giving",
                table: "Receipt",
                column: "DonationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Receipt_Number",
                schema: "Giving",
                table: "Receipt",
                column: "Number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Volunteer_FirstNameLastName",
                schema: "Giving",
                table: "Volunteer",
                columns: new[] { "FirstName", "LastName" });

            migrationBuilder.CreateIndex(
                name: "IX_Volunteer_VolunteerTeamId",
                schema: "Giving",
                table: "Volunteer",
                column: "VolunteerTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_VolunteerProfile_Email",
                schema: "Giving",
                table: "VolunteerProfile",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VolunteerProfile_VolunteerId",
                schema: "Giving",
                table: "VolunteerProfile",
                column: "VolunteerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Participation",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "Receipt",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "VolunteerProfile",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "Assignment",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "Donation",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "Volunteer",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "Campaign",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "Donor",
                schema: "Giving");

            migrationBuilder.DropTable(
                name: "VolunteerTeam",
                schema: "Giving");
        }
    }
}
