Feature: Become an intermediary
	In order to redistribute donations and manage distribution points
	As a Sensitive Soul representing an organization
	I want to apply to become an intermediary

Background:
	Given the administrator "Admin"
	And "Alice" applied to become an intermediary for the "Association" "Les Restos du Coeur"

Scenario: An administrator approves an application
	When "Admin" approves the application
	Then the application is "Approved"
	And "Alice" has been granted the "intermediary" role in the identity provider

Scenario: An administrator rejects an application with an explanation
	When "Admin" rejects the application because "Unknown organization"
	Then the application is "Rejected"
	And no role has been granted in the identity provider

Scenario: An application is already pending
	When "Alice" applies to become an intermediary for the "Association" "Another one"
	Then the request is rejected as a conflict

Scenario: Only an administrator can review an application
	When "Bob" approves the application
	Then the request is rejected as forbidden

# Official number of the organization

Scenario: An organization must give its registration number
	When "Bob" applies to become an intermediary for the "Association" "Soup for all" without registration number
	Then the request is rejected as invalid

Scenario: An individual has no registration number
	When "Bob" applies to become an intermediary for the "Individual" "Bob" without registration number
	Then the request is accepted

Scenario: A registration number must look like one
	When "Bob" applies to become an intermediary for the "Association" "Soup for all" with the registration number "soon"
	Then the request is rejected by a business rule

Scenario: The administrators know that a registration number is already used by someone else
	When "Bob" applies to become an intermediary for the "Association" "Les Restos" with the registration number "BE 0403.170.701"
	Then "Admin" sees that the application of "Bob" uses the same number as "Alice"

# Charter

Scenario: The charter must be accepted to become an intermediary
	When "Bob" applies to become an intermediary for the "Association" "Soup for all" without accepting the charter
	Then the request is rejected as invalid
