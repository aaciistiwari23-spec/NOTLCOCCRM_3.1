using Microsoft.EntityFrameworkCore;
using NCC_MMS.Models;
using System.Diagnostics;

namespace NCC_MMS.Data
{
    public static class ChamberInitializer
    {
        public static void Initialize(IServiceProvider serviceProvider,
            bool DeleteDatabase = false, bool UseMigrations = true, bool SeedSampleData = true)
        {
            using (var context = new ChamberContext(
                serviceProvider.GetRequiredService<DbContextOptions<ChamberContext>>()))
            {
                #region Prepare the Database
                try
                {
                    if (DeleteDatabase)
                    {
                        context.Database.EnsureDeleted();
                    }

                    if (UseMigrations)
                    {
                        context.Database.Migrate();
                    }
                    else
                    {
                        context.Database.EnsureCreated();
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.GetBaseException().Message);
                }
                #endregion

                #region Seed Required Data
                try
                {
                    // 1. Membership Statuses
                    if (!context.MembershipStatuses.Any())
                    {
                        string[] statuses = { "Active", "Pending", "Expired", "Archived", "Cancelled" };
                        foreach (string s in statuses)
                        {
                            context.MembershipStatuses.Add(new MembershipStatus { Name = s });
                        }
                        context.SaveChanges();
                    }

                    // 2. Cancellation Reasons
                    if (!context.CancellationReasons.Any())
                    {
                        string[] reasons = {
                            "Business Closed Permanently", "Relocated out of Region", "Budget Constraints / Cost",
                            "Lack of Engagement / Time", "Merged with another company", "Dissatisfied with Chamber benefits",
                            "Owner Retired", "Changed Business Focus", "Membership fees too high", "No measurable ROI",
                            "Severe Staffing Issues", "Filing for Bankruptcy", "Shifted to Online-Only Model",
                            "No longer B2B focused", "Management / Ownership Change", "Economic Downturn",
                            "Joined a competing association", "Did not use the networking events", "Duplicate corporate membership", "Other / Unspecified"
                        };

                        foreach (string r in reasons)
                        {
                            context.CancellationReasons.Add(new CancellationReason { Reason = r });
                        }
                        context.SaveChanges();
                    }

                    // 3. Membership Types - keep only the current standard three
                    if (!context.MembershipTypes.Any())
                    {
                        context.MembershipTypes.AddRange(
                            new MembershipType { Name = "Associate" },
                            new MembershipType { Name = "Not For Profit" },
                            new MembershipType { Name = "Standard Business" }
                        );
                        context.SaveChanges();
                    }

                    // 4. Categories & Subcategories
                    if (!context.MembershipCategories.Any())
                    {
                        var cat1 = new MembershipCategory { Name = "Tourism & Hospitality" };
                        var cat2 = new MembershipCategory { Name = "Retail & Commerce" };
                        var cat3 = new MembershipCategory { Name = "Professional Services" };

                        context.MembershipCategories.AddRange(cat1, cat2, cat3);
                        context.SaveChanges();

                        context.MembershipSubCategories.AddRange(
                            new MembershipSubCategory { Name = "Winery", MembershipCategoryID = cat1.ID },
                            new MembershipSubCategory { Name = "Hotel/Motel", MembershipCategoryID = cat1.ID },
                            new MembershipSubCategory { Name = "Restaurant", MembershipCategoryID = cat1.ID },
                            new MembershipSubCategory { Name = "Boutique", MembershipCategoryID = cat2.ID },
                            new MembershipSubCategory { Name = "Grocery", MembershipCategoryID = cat2.ID },
                            new MembershipSubCategory { Name = "Accounting", MembershipCategoryID = cat3.ID },
                            new MembershipSubCategory { Name = "Legal", MembershipCategoryID = cat3.ID }
                        );
                        context.SaveChanges();
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.GetBaseException().Message);
                }
                #endregion

                #region Seed Sample Data
                if (SeedSampleData)
                {
                    try
                    {
                        // 5. Members, Contacts, and Notes
                        if (!context.Members.Any())
                        {
                            int activeId = context.MembershipStatuses.FirstOrDefault(s => s.Name == "Active")?.ID ?? 1;
                            int pendingId = context.MembershipStatuses.FirstOrDefault(s => s.Name == "Pending")?.ID ?? 2;
                            int expiredId = context.MembershipStatuses.FirstOrDefault(s => s.Name == "Expired")?.ID ?? 3;
                            int archivedId = context.MembershipStatuses.FirstOrDefault(s => s.Name == "Archived")?.ID ?? 4;
                            int cancelledId = context.MembershipStatuses.FirstOrDefault(s => s.Name == "Cancelled")?.ID ?? 5;

                            int associateTypeId = context.MembershipTypes.FirstOrDefault(mt => mt.Name == "Associate")?.ID ?? 1;
                            int notForProfitTypeId = context.MembershipTypes.FirstOrDefault(mt => mt.Name == "Not For Profit")?.ID ?? 2;
                            int standardBusinessTypeId = context.MembershipTypes.FirstOrDefault(mt => mt.Name == "Standard Business")?.ID ?? 3;

                            var reasonIds = context.CancellationReasons.Select(r => r.ID).ToArray();
                            var subCatIds = context.MembershipSubCategories.Select(s => s.ID).ToArray();

                            string[] businessNames = {
                                "Peller Estates", "Shaw Festival", "Prince of Wales Hotel", "Treadwell Cuisine",
                                "Vintage Hotels", "Ravine Vineyard", "Cows Ice Cream", "Greaves Jams",
                                "Irish Design", "Niagara Apothecary", "Garrison House", "Trius Winery",
                                "Two Sisters Vineyards", "Jackson-Triggs", "Stratus Vineyards", "Oast House Brewers",
                                "Silversmith Brewing", "Peninsula Inn", "Queen's Landing", "Pillar and Post",
                                "NOTL Wellness Studio", "Lakeview Legal Group", "Old Town Accounting",
                                "Niagara Market House", "Heritage Floral", "Maple Leaf Café",
                                "Vineyard Event Co.", "Queen Street Bakery", "Harbour Gifts",
                                "Community Care NOTL", "Artisan Cheese Co.", "Cottage Country Décor",
                                "Niagara Cycling Tours", "Wellness on Queen", "Historic Homes Realty",
                                "Niagara Print House", "Harvest Table Foods", "The Garden Collective",
                                "Lakeside Media Works", "NOTL Community Foundation"
                            };

                            string[] streetNames = {
                                "Queen St", "King St", "Mississagua St", "Mary St", "Victoria St",
                                "Johnson St", "Regent St", "Picton St", "Anderson Ln", "Gate St"
                            };

                            string[] jobTitles = {
                                "General Manager", "Owner", "Executive Director", "Operations Manager",
                                "Marketing Lead", "Business Development Manager", "Office Administrator"
                            };

                            string[] firstNames = { "John", "Jane", "Mike", "Sarah", "Chris", "Emma", "David", "Laura", "James", "Olivia", "Daniel", "Sophia" };
                            string[] lastNames = { "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis", "Wilson", "Moore", "Taylor", "Clark" };

                            Random random = new Random();

                            for (int i = 0; i < businessNames.Length; i++)
                            {
                                // Status distribution:
                                // 70% Active
                                // 8% Pending
                                // 8% Expired
                                // 7% Archived
                                // 7% Cancelled
                                int roll = random.Next(1, 101);
                                int assignedStatusId;
                                int? assignedReasonId = null;

                                if (roll <= 70)
                                {
                                    assignedStatusId = activeId;
                                }
                                else if (roll <= 78)
                                {
                                    assignedStatusId = pendingId;
                                }
                                else if (roll <= 86)
                                {
                                    assignedStatusId = expiredId;
                                }
                                else if (roll <= 93)
                                {
                                    assignedStatusId = archivedId;
                                }
                                else
                                {
                                    assignedStatusId = cancelledId;

                                    if (reasonIds.Length > 0)
                                    {
                                        assignedReasonId = reasonIds[random.Next(reasonIds.Length)];
                                    }
                                }

                                // Membership Type distribution across the standard three
                                // 20% Associate, 20% Not For Profit, 60% Standard Business
                                int typeRoll = random.Next(1, 101);
                                int assignedMembershipTypeId;
                                int employeeCount;

                                if (typeRoll <= 20)
                                {
                                    assignedMembershipTypeId = associateTypeId;
                                    employeeCount = random.Next(1, 8);
                                }
                                else if (typeRoll <= 40)
                                {
                                    assignedMembershipTypeId = notForProfitTypeId;
                                    employeeCount = random.Next(2, 18);
                                }
                                else
                                {
                                    assignedMembershipTypeId = standardBusinessTypeId;
                                    employeeCount = random.Next(4, 150);
                                }

                                double annualFee = assignedMembershipTypeId switch
                                {
                                    var id when id == associateTypeId => 325,
                                    var id when id == notForProfitTypeId => 350,
                                    _ => employeeCount switch
                                    {
                                        >= 1 and <= 3 => 350,
                                        >= 4 and <= 10 => 400,
                                        >= 11 and <= 20 => 475,
                                        >= 21 and <= 35 => 520,
                                        _ => 650
                                    }
                                };

                                var joinedDate = DateTime.Today.AddDays(-random.Next(120, 1800));
                                var renewalDate = DateTime.Today.AddDays(random.Next(-90, 365));

                                var m = new Member
                                {
                                    BusinessName = businessNames[i],
                                    StreetAddress = $"{random.Next(10, 999)} {streetNames[random.Next(streetNames.Length)]}",
                                    City = "Niagara-on-the-Lake",
                                    Province = "Ontario",
                                    PostalCode = "L0S 1J0",
                                    EmployeeCount = employeeCount,
                                    MembershipTypeID = assignedMembershipTypeId,
                                    AnnualFee = annualFee,
                                    IsDiscountParticipant = assignedStatusId == activeId && random.Next(0, 100) < 60,
                                    WebsiteUrl = $"https://www.{businessNames[i].Replace(" ", "").Replace("'", "").Replace(".", "").ToLower()}.ca",
                                    InstagramUrl = random.Next(0, 100) < 55 ? $"https://instagram.com/{businessNames[i].Replace(" ", "").Replace("'", "").Replace(".", "").ToLower()}" : null,
                                    FacebookUrl = random.Next(0, 100) < 50 ? $"https://facebook.com/{businessNames[i].Replace(" ", "").Replace("'", "").Replace(".", "").ToLower()}" : null,
                                    LinkedInUrl = random.Next(0, 100) < 35 ? $"https://linkedin.com/company/{businessNames[i].Replace(" ", "").Replace("'", "").Replace(".", "").ToLower()}" : null,
                                    DateJoined = joinedDate,
                                    RenewalDate = renewalDate,
                                    MembershipStatusID = assignedStatusId,
                                    CancellationReasonID = assignedReasonId,
                                    MemberClassifications = new List<MemberClassification>()
                                };

                                // Assign 1-2 classifications
                                m.MemberClassifications.Add(new MemberClassification
                                {
                                    MembershipSubCategoryID = subCatIds[random.Next(subCatIds.Length)]
                                });

                                if (random.Next(0, 100) < 45)
                                {
                                    int secondSub = subCatIds[random.Next(subCatIds.Length)];
                                    if (!m.MemberClassifications.Any(c => c.MembershipSubCategoryID == secondSub))
                                    {
                                        m.MemberClassifications.Add(new MemberClassification
                                        {
                                            MembershipSubCategoryID = secondSub
                                        });
                                    }
                                }

                                context.Members.Add(m);
                                context.SaveChanges();

                                int contactCount = random.Next(1, 3);

                                for (int c = 0; c < contactCount; c++)
                                {
                                    context.Contacts.Add(new Contact
                                    {
                                        MemberID = m.ID,
                                        FirstName = firstNames[random.Next(firstNames.Length)],
                                        LastName = lastNames[random.Next(lastNames.Length)],
                                        Email = c == 0
                                            ? $"info@{businessNames[i].Replace(" ", "").Replace("'", "").Replace(".", "").ToLower()}.ca"
                                            : $"contact{c}@{businessNames[i].Replace(" ", "").Replace("'", "").Replace(".", "").ToLower()}.ca",
                                        Phone = $"905555{random.Next(1000, 9999)}",
                                        JobTitle = jobTitles[random.Next(jobTitles.Length)]
                                    });
                                }

                                context.MemberNotes.Add(new MemberNote
                                {
                                    MemberID = m.ID,
                                    Content = "Initial membership profile created and verified.",
                                    CreatedDate = joinedDate
                                });

                                if (assignedStatusId == cancelledId)
                                {
                                    context.MemberNotes.Add(new MemberNote
                                    {
                                        MemberID = m.ID,
                                        Content = "Membership marked as cancelled and cancellation reason recorded.",
                                        CreatedDate = renewalDate
                                    });
                                }

                                context.SaveChanges();
                            }
                        }

                        // 6. Discount Offers
                        if (!context.DiscountOffers.Any())
                        {
                            var activeMembers = context.Members
                                .Where(m => m.MembershipStatus != null &&
                                            m.MembershipStatus.Name == "Active" &&
                                            m.IsDiscountParticipant)
                                .Select(m => m.ID)
                                .ToArray();

                            if (activeMembers.Length > 0)
                            {
                                Random random = new Random();

                                string[] offerTitles = {
                                    "10% Off Corporate Catering", "Free Initial Consultation", "15% Off Web Design Services",
                                    "BOGO Lunch Special", "Discounted Office Supplies", "20% Off Venue Rental",
                                    "Free SEO Audit", "10% Off Fleet Maintenance", "Discounted IT Support Rate",
                                    "Free Shipping on Local Orders", "15% Off Team Building Events", "Waived Setup Fees",
                                    "20% Off Annual Accounting Review", "Free Social Media Strategy Session", "10% Off Graphic Design",
                                    "Discounted Employee Wellness Program", "15% Off Legal Document Review", "Free Coffee with Purchase",
                                    "Discounted Commercial Cleaning", "20% Off Printing Services", "15% Off Business Lunches",
                                    "Free Tasting Upgrade", "Preferred Booking Rate", "Discounted Photography Session",
                                    "10% Off Event Planning", "Complimentary Brand Review", "Seasonal Member Promo",
                                    "Discounted Gift Bundles", "Special Chamber Shopper Deal", "Free Consultation Package"
                                };

                                int offersToCreate = Math.Min(30, offerTitles.Length);

                                for (int i = 0; i < offersToCreate; i++)
                                {
                                    int offeringMemberId = activeMembers[random.Next(activeMembers.Length)];

                                    var offer = new DiscountOffer
                                    {
                                        OfferingMemberID = offeringMemberId,
                                        Title = offerTitles[i],
                                        Description = $"As a proud Chamber member, we are offering {offerTitles[i].ToLower()} to all active network members. Present your Chamber member card at checkout.",
                                        PromoCode = random.Next(0, 100) < 70 ? $"NOTL2026-{i + 1}" : null,
                                        StartDate = DateTime.Today.AddDays(-random.Next(1, 120)),
                                        EndDate = DateTime.Today.AddDays(random.Next(30, 365)),
                                        IsActive = random.Next(0, 100) < 85,
                                        Terms = "Cannot be combined with other promotions. Offer subject to availability.",
                                        RedemptionUrl = random.Next(0, 100) < 35 ? $"https://offers.notlchamber.ca/offer/{i + 1}" : null
                                    };

                                    context.DiscountOffers.Add(offer);
                                }

                                context.SaveChanges();
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.GetBaseException().Message);
                    }
                }
                #endregion
            }
        }
    }
}