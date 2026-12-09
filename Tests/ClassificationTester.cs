using Support_Ticket_Classifier;
using Xunit;

namespace Tests
{
    public class ClassificationTester
    {
        private readonly Classifier _classifier;

        public ClassificationTester()
        {
            _classifier = new Classifier();
        }

        public static TheoryData<Ticket?> InvalidTicketsData() => new TheoryData<Ticket?>()
        {
            (Ticket?) null,
            new Ticket(message: null,          hoursWaiting: 12, affectedUsers: 2,   isSecurityRelated: true),
            new Ticket(message: "",            hoursWaiting: 12, affectedUsers: 200, isSecurityRelated: true, category: TicketCategory.Technical),
            new Ticket(message: "      ",      hoursWaiting: 30, affectedUsers: 2,   isSecurityRelated: true, category: TicketCategory.Billing),
            new Ticket(message: "description", hoursWaiting: 12, affectedUsers: 2,   isSecurityRelated: true, category: (TicketCategory) 12331),
            new Ticket(message: "description", hoursWaiting: 12, affectedUsers: 2,   isSecurityRelated: true, customer: new CustomerInfo(null, SubscriptionType.Free)),
            new Ticket(message: "description", hoursWaiting: 12, affectedUsers: 2,   isSecurityRelated: true, customer: new CustomerInfo("", SubscriptionType.Free)),
            new Ticket(message: "description", hoursWaiting: 12, affectedUsers: 2,   isSecurityRelated: true, customer: new CustomerInfo("   ", SubscriptionType.Free)),
            new Ticket(message: "description", hoursWaiting: 12, affectedUsers: 2,   isSecurityRelated: true, customer: new CustomerInfo("Test", (SubscriptionType)(-1))),
            new Ticket(message: "description", hoursWaiting: 12, affectedUsers: 2,   isSecurityRelated: true) { Id = 0 }
        };

        public static TheoryData<Ticket> ExceededWaitingTimeTickets() => new TheoryData<Ticket>()
        {
            new Ticket(message: "General issue", hoursWaiting: 50, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.General, customer: new CustomerInfo("John Doe", SubscriptionType.Standard)),
            new Ticket(message: "Billing issue", hoursWaiting: 20, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.Billing, customer: new CustomerInfo("Jane Doe", SubscriptionType.Premium)),
            new Ticket(message: "Technical issue", hoursWaiting: 90, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.Technical, customer: new CustomerInfo("Alice Smith", SubscriptionType.Free)),
        };

        public static TheoryData<Ticket> GeneralFreeTickets() => new TheoryData<Ticket>()
        {
            new Ticket(message: "General issue", hoursWaiting: 12, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.General, customer: new CustomerInfo("John Doe", SubscriptionType.Free)),
            new Ticket(message: "General issue", hoursWaiting: 5,  affectedUsers: 1, isSecurityRelated: false, category: TicketCategory.General, customer: new CustomerInfo("Jane Doe", SubscriptionType.Free)),
            new Ticket(message: "General issue", hoursWaiting: 20, affectedUsers: 3, isSecurityRelated: false, category: TicketCategory.General, customer: new CustomerInfo("Alice Smith", SubscriptionType.Free)),
            new Ticket(message: "General issue", hoursWaiting: 15, affectedUsers: 4, isSecurityRelated: false, category: TicketCategory.General, customer: new CustomerInfo("Bob Johnson", SubscriptionType.Free)),
        };

        public static TheoryData<Ticket> CommonValidTickets() => new TheoryData<Ticket>()
        {
            new Ticket(message: "General issue", hoursWaiting: 12, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.General, customer: new CustomerInfo("John Doe", SubscriptionType.Standard)),
            new Ticket(message: "Billing issue", hoursWaiting: 5,  affectedUsers: 1, isSecurityRelated: false, category: TicketCategory.Billing, customer: new CustomerInfo("Jane Doe", SubscriptionType.Premium)),
            new Ticket(message: "Technical issue", hoursWaiting: 20, affectedUsers: 3, isSecurityRelated: false, category: TicketCategory.Technical, customer: new CustomerInfo("Alice Smith", SubscriptionType.Standard)),
        };

        // Case 1:
        [Theory]
        [MemberData(nameof(InvalidTicketsData))]
        public void Classify_InvalidTicket_ReturnsInvalidPriorityAndNoDestination(Ticket? ticket)
        {
            var result = _classifier.Classify(ticket);

            Assert.Equal(Priority.Invalid, result.priority);
            Assert.Equal(Destination.None, result.destination);
        }

        // Case 2:
        [Fact]
        public void Classify_SecurityTicket_ReturnsCriticalPriorityAndSecurityDestination()
        {
            var ticket = new Ticket(message: "Security issue", hoursWaiting: 12, affectedUsers: 2, isSecurityRelated: true);
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.Critical, result.priority);
            Assert.Equal(Destination.Security, result.destination);
        }

        //Case 3:
        [Fact]
        public void Classify_TechnicalTicketWithManyAffectedUsers_ReturnsCriticalPriorityAndTechnicalDestination()
        {
            var ticket = new Ticket(message: "Technical issue", hoursWaiting: 12, affectedUsers: 150, isSecurityRelated: false, category: TicketCategory.Technical);
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.Critical, result.priority);
            Assert.Equal(Destination.Technical, result.destination);
        }

        // Case 4:
        [Fact]
        public void Classify_PremiumCustomerWithTechnicalIssue_ReturnsHighPriorityAndTechnicalDestination()
        {
            var ticket = new Ticket(message: "Technical issue", hoursWaiting: 12, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.Technical, customer: new CustomerInfo("John Doe", SubscriptionType.Premium));
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.High, result.priority);
            Assert.Equal(Destination.Technical, result.destination);
        }

        // Case 5:
        [Fact]
        public void Classify_BillingTicketWaitingOver24Hours_ReturnsHighPriorityAndBillingDestination()
        {
            var ticket = new Ticket(message: "Billing issue", hoursWaiting: 25, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.Billing);
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.High, result.priority);
            Assert.Equal(Destination.Billing, result.destination);
        }

        // Case 6:
        [Theory]
        [MemberData(nameof(ExceededWaitingTimeTickets))]
        public void Classify_TicketWithExceededWaitingTime_ReturnsHighPriorityAndCorrespondingDestination(Ticket ticket)
        {
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.High, result.priority);
            Assert.Equal((Destination)(int)ticket.Category, result.destination);
        }

        // Case 7:
        [Fact]
        public void Classify_AccountTicketWithNoCustomerInfo_ReturnsNormalPriorityAndAccountDestination()
        {
            var ticket = new Ticket(message: "Account issue", hoursWaiting: 12, affectedUsers: 2, isSecurityRelated: false, category: TicketCategory.Account);
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.Normal, result.priority);
            Assert.Equal(Destination.Account, result.destination);
        }

        // Case 8:
        [Theory]
        [MemberData(nameof(GeneralFreeTickets))]
        public void Classify_GeneralTicketFromFreeUser_ReturnsLowPriorityAndGeneralDestination(Ticket ticket)
        {
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.Low, result.priority);
            Assert.Equal(Destination.General, result.destination);
        }

        // Case 9:
        [Theory]
        [MemberData(nameof(CommonValidTickets))]
        public void Classify_CommonValidTicket_ReturnsNormalPriorityAndCorrespondingDestination(Ticket ticket)
        {
            var result = _classifier.Classify(ticket);
            Assert.Equal(Priority.Normal, result.priority);
            Assert.Equal((Destination)(int)ticket.Category, result.destination);
        }
    }
}
